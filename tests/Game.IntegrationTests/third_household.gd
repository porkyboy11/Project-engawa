extends SceneTree
## Four residents in the real town: distinct sprites, observation cycling,
## clicking, following, talking to the nearest neighbour (Sachi, then Hana)
## and a version-2 save/load that leaves household-v1.json alone.
var failed := false
var scene: Node

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func button(id: String) -> Button:
	return scene.find_child(id, true, false) as Button

func key(action: String) -> void:
	var event: InputEventKey = InputMap.action_get_events(action)[0].duplicate()
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)
	await process_frame

func hold(action: String, frames: int) -> void:
	Input.action_press(action)
	for i in frames: await process_frame
	Input.action_release(action)

func talk_to(expected: String) -> void:
	var talk := button("Talk")
	var waited := 0
	while (not talk.visible or talk.text != "Talk to " + expected) and waited < 30:
		await process_frame
		waited += 1
	check(talk.visible and talk.text == "Talk to " + expected, "Nearest neighbour is %s" % expected)
	if not talk.visible:
		return
	talk.pressed.emit()
	await process_frame
	var conversation := scene.find_child("Conversation", true, false) as Control
	var speech := scene.find_child("Speech", true, false) as Label
	var clock := scene.find_child("Clock", true, false) as Label
	check(conversation.visible and speech.text.begins_with(expected), "Conversation opens with %s" % expected)
	check(not button("BorrowMug").visible, "%s never offers Aki's mug loan" % expected)
	var stamp := clock.text
	for i in 5: await process_frame
	check(clock.text == stamp, "Conversation still pauses the clock")
	button("Ask").pressed.emit()
	await process_frame
	check(speech.text.begins_with(expected) and speech.text.length() > expected.length() + 2, "%s answers a personal question" % expected)
	button("Bye").pressed.emit()
	await process_frame
	check(not conversation.visible, "Conversation closes")
	await process_frame

func run() -> void:
	var v1_path := "user://household-v1.json"
	var v1_existed := FileAccess.file_exists(v1_path)
	var v1_before := FileAccess.get_file_as_string(v1_path) if v1_existed else ""
	var main: PackedScene = load("res://scenes/movement_sandbox.tscn")
	scene = main.instantiate()
	scene.PlayerAppearance = 0
	scene.NeighbourAppearance = 0
	root.add_child(scene)
	current_scene = scene
	for i in 3: await process_frame
	var error := scene.find_child("TownError", true, false) as Label
	if error != null:
		check(false, "Town did not load (recompile generated world content): " + error.text)
		quit(1)
		return
	var traveller := scene.get_node("Traveller") as Sprite2D
	var camera := scene.get_node("Camera") as Camera2D
	var hint := scene.find_child("Hint", true, false) as Label
	var names := ["Aki", "Mio", "Hana", "Sachi"]
	var textures := {}
	for resident_name in names:
		var sprite := scene.get_node_or_null(resident_name) as Sprite2D
		check(sprite != null and sprite.texture != null, "%s exists with a sprite texture" % resident_name)
		if sprite != null and sprite.texture != null:
			textures[sprite.texture.resource_path] = resident_name
	check(textures.size() == 4, "All four residents use distinct existing sprites: %s" % str(textures.keys()))
	for node_name in ["ResidentInspector", "MioInspector", "HanaInspector", "SachiInspector",
			"FollowAki", "FollowMio", "FollowHana", "FollowSachi",
			"AkiThought", "MioThought", "HanaThought", "SachiThought"]:
		check(scene.find_child(node_name, true, false) != null, "Unique node %s exists" % node_name)
	check(scene.find_children("PlayerNeeds", "Label", true, false).size() == 1, "Exactly one shared PlayerNeeds label")

	# Observation starts on Aki, then cycles through all four with the switch.
	var here := traveller.position
	await key("observe")
	check(hint != null and hint.text.contains("OBSERVING"), "Observation starts without following")
	check((scene.find_child("ResidentInspector", true, false) as Control).visible, "Aki's inspector is visible")
	check(not (scene.find_child("HanaInspector", true, false) as Control).visible, "Hana's inspector stays hidden")
	button("AkiSwitch").pressed.emit()
	await process_frame
	check((scene.find_child("MioInspector", true, false) as Control).visible and hint.text.contains("FOLLOWING MIO"), "Cycle Aki to Mio")
	button("MioSwitch").pressed.emit()
	await process_frame
	var hana_report := scene.find_child("HanaReport", true, false) as Label
	check((scene.find_child("HanaInspector", true, false) as Control).visible and hint.text.contains("FOLLOWING HANA"), "Cycle Mio to Hana")
	check(not (scene.find_child("ResidentInspector", true, false) as Control).visible, "Only the selected inspector shows")
	check(hana_report != null and not hana_report.text.contains("Coral mug") and not hana_report.text.contains("Actual") and not hana_report.text.contains("neighbour_cup"), "Hana's inspector does not know about Aki's mug")
	button("HanaSwitch").pressed.emit()
	await process_frame
	check((scene.find_child("SachiInspector", true, false) as Control).visible and hint.text.contains("FOLLOWING SACHI"), "Cycle Hana to Sachi")
	button("SachiSwitch").pressed.emit()
	await process_frame
	check((scene.find_child("ResidentInspector", true, false) as Control).visible and hint.text.contains("FOLLOWING AKI"), "Cycle Sachi back to Aki")

	# Clicking Hana's sprite selects and follows her without moving the player.
	var hana := scene.get_node("Hana") as Sprite2D
	var before_camera := camera.position
	var click := InputEventMouseButton.new()
	click.button_index = MOUSE_BUTTON_LEFT
	click.pressed = true
	click.position = scene.get_canvas_transform() * hana.position
	click.global_position = click.position
	# True pushes the event in local viewport coordinates, matching the transform above.
	root.push_input(click, true)
	var release := InputEventMouseButton.new()
	release.button_index = MOUSE_BUTTON_LEFT
	release.pressed = false
	release.position = click.position
	release.global_position = click.position
	root.push_input(release, true)
	for i in 3: await process_frame
	check((scene.find_child("HanaInspector", true, false) as Control).visible and hint.text.contains("FOLLOWING HANA"), "Clicking Hana selects her")
	check(camera.position.distance_to(before_camera) > 1.0, "Following Hana moves the camera")
	check(traveller.position == here, "Following never moves the player")
	check(button("FollowHana").text.contains("Following Hana"), "Follow button names Hana")
	await key("home_camera")
	check(not (scene.find_child("HanaInspector", true, false) as Control).visible and traveller.position == here, "Return to the unchanged player")
	check((scene.find_child("PlayerNeeds", true, false) as Label).visible, "Returning restores the player needs")

	# Walk to the shore where all four neighbours start: down 3, right 16, down 5.
	for step in [["walk_down", 15], ["walk_right", 80], ["walk_down", 25]]:
		await hold(step[0], step[1])
	# The player now shares Sachi's tile; she is the nearest of the four.
	await talk_to("Sachi")
	# One tile left puts the player between Hana and Sachi; Hana wins the tie.
	await hold("walk_left", 5)
	await talk_to("Hana")

	# Save writes schema version 2 under the v2 filename and leaves v1 alone.
	button("SaveGame").pressed.emit()
	await process_frame
	var path := "user://household-test-%d.json" % OS.get_process_id()
	check(FileAccess.file_exists(path), "Save written to isolated file")
	var saved := FileAccess.get_file_as_string(path)
	check(saved.contains("\"Version\": 2") or saved.contains("\"Version\":2"), "Save uses household schema version 2")
	check(saved.contains("\"hana\"") and saved.contains("\"sachi\""), "Save stores Hana and Sachi")
	check(FileAccess.file_exists(v1_path) == v1_existed and (FileAccess.get_file_as_string(v1_path) if v1_existed else "") == v1_before, "Legacy household-v1.json is untouched")
	var stamp := (scene.find_child("Clock", true, false) as Label).text
	button("LoadGame").pressed.emit()
	for i in 6: await process_frame
	scene = current_scene
	for resident_name in names:
		check(scene.get_node_or_null(resident_name) != null, "Reload keeps %s" % resident_name)
	check(scene.find_child("HanaInspector", true, false) != null and scene.find_child("FollowSachi", true, false) != null, "Reload keeps new household UI nodes")
	check((scene.find_child("Clock", true, false) as Label).text == stamp, "Reload restores the clock")
	DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	if not failed: print("Engawa third household passed")
	quit(1 if failed else 0)
