extends SceneTree
## Dialogue, neighbours, a new cottage and a save/reload with an occupied hand.
var failed := false
var scene: Node

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func button(id: String) -> Button:
	return scene.find_child(id,true,false) as Button

func key(action: String) -> void:
	var event: InputEventKey = InputMap.action_get_events(action)[0].duplicate()
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)
	await process_frame

func run() -> void:
	var main: PackedScene = load("res://scenes/movement_sandbox.tscn")
	scene = main.instantiate()
	scene.PlayerAppearance = 0
	scene.NeighbourAppearance = 0
	var town := scene.get_node("Town")
	var third: Node2D = load("res://world/cottage.tscn").instantiate()
	third.name = "HillHouse"
	town.add_child(third)
	third.position = Vector2(46, 12) * 32
	third.add_furniture("table", Vector2i(1,2))
	third.add_furniture("kitchen_sink", Vector2i(6,0))
	for y in range(12, 21):
		for x in range(44, 57): town.get_node("Ground").set_cell(Vector2i(x,y),0,Vector2i(0,0))
	town.get_node("Ornaments").set_cell(Vector2i(45,14),0,Vector2i(1,0))
	root.add_child(scene)
	await process_frame
	check(scene.has_node("hill_house"), "Third visual cottage loads into the playable world")
	check(town.get_node("Ornaments")._sprites.size() == 1, "Ornament appears on independent layer")
	scene.queue_free()
	await process_frame
	# Use the real default map for a save, including the user's gates.
	scene = main.instantiate()
	scene.PlayerAppearance = 0
	scene.NeighbourAppearance = 0
	root.add_child(scene)
	current_scene = scene
	for i in 3: await process_frame
	var weather := scene.find_child("Weather", true, false) as OptionButton
	weather.item_selected.emit(2)
	await process_frame
	var mist := scene.find_child("SeaMist", true, false) as ColorRect
	check(mist.material.get_shader_parameter("rain") == 1., "Preview rain")
	if ResourceLoader.exists("res://assets/original/audio/music/salt_on_the_windowsill.wav"):
		check(scene.get_node("TownAudio/Music").playing, "Local music starts")
		button("AudioButton").pressed.emit()
		check(scene.find_child("AudioSettings",true,false).visible, "Mixer opens")
		scene.find_child("MusicSlider",true,false).value = 27
		check(abs(db_to_linear(AudioServer.get_bus_volume_db(AudioServer.get_bus_index("Music"))) - .27) < .001,"Mixer changes music gain")
		button("AudioDoneButton").pressed.emit()
	for step in [["walk_down",15],["walk_right",80],["walk_down",25]]:
		Input.action_press(step[0])
		for i in step[1]: await process_frame
		Input.action_release(step[0])
	await process_frame
	check(button("Talk").visible, "Meet Aki at the shore")
	if ResourceLoader.exists("res://assets/original/audio/footsteps/sand_01.wav"):
		var sand := false
		for voice in scene.get_node("TownAudio").get_children():
			if voice is AudioStreamPlayer2D and voice.stream and "sand_" in voice.stream.resource_path: sand = true
		check(sand, "Beach walking selected a sand footstep")
	button("Talk").pressed.emit()
	await process_frame
	var conversation := scene.find_child("Conversation", true, false) as Control
	check(conversation.visible, "Conversation opens")
	var clock := scene.find_child("Clock", true, false) as Label
	var stamp := clock.text
	for i in 55: await process_frame
	check(clock.text == stamp, "Dialogue pauses the world")
	button("WalkTogether").pressed.emit()
	await process_frame
	check(scene.get_node("Handhold").visible and not conversation.visible, "Hand link starts and dialogue closes")
	await key("pause_time")
	button("SaveGame").pressed.emit()
	var path := "user://household-test-%d.json" % OS.get_process_id()
	check(FileAccess.file_exists(path), "Save written to isolated file")
	await key("pause_time")
	button("Talk").pressed.emit()
	await process_frame
	check(not scene.get_node("Handhold").visible, "Release")
	button("LoadGame").pressed.emit()
	for i in 6: await process_frame
	scene = current_scene
	if ResourceLoader.exists("res://assets/original/audio/music/salt_on_the_windowsill.wav"):
		check(scene.find_child("MusicSlider",true,false).value == 27,"Mixer setting persists")
	check(scene.get_node("Handhold").visible and button("RightHand").text.contains("Holding"), "Load restores link and hands")
	check(scene.find_child("Clock",true,false).text == stamp, "Restore the clock")
	button("Talk").pressed.emit()
	await process_frame
	check(scene.get_node("Handhold").visible, "Manual pause protects the hand link")
	await key("pause_time")
	button("Talk").pressed.emit()
	await process_frame
	await key("pause_time")
	stamp = scene.find_child("Clock",true,false).text
	button("Talk").pressed.emit()
	await process_frame
	check(scene.find_child("Conversation",true,false).visible, "Can open dialogue during manual pause")
	button("Bye").pressed.emit()
	await process_frame
	check(scene.find_child("Clock",true,false).text == stamp, "Conversation leaves manual pause in place")
	var broken := FileAccess.open(path, FileAccess.WRITE)
	broken.store_string("{incomplete")
	broken.close()
	button("LoadGame").pressed.emit()
	await process_frame
	check(scene == current_scene and scene.find_child("ActionResult",true,false).text.contains("Day unchanged"), "Damaged save leaves the running day intact")
	DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	if not failed: print("Engawa household passed")
	quit(1 if failed else 0)
