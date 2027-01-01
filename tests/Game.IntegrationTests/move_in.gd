extends SceneTree
## A pair of namesakes on an otherwise untouched map. Exercise the actual
## Inspector resource -> snapshot -> simulation -> HUD -> save path.
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func run() -> void:
	if not OS.get_cmdline_user_args().has("--check-bindings"):
		push_error("Use -- --check-bindings to isolate the test save")
		quit(1)
		return
	var scene: Node = load("res://scenes/movement_sandbox.tscn").instantiate()
	var town := scene.get_node("Town")
	var house: Node2D = load("res://world/presets/seaside_house.tscn").instantiate()
	house.name = "PineHouse"
	house.room_id = "pine_house"
	house.position = Vector2(46, 12) * 32
	house.starting_food = 9
	var original: Texture2D = house.facade_texture()
	house.use_facade_kit = true
	var combinations := {}
	for roof_index in 3:
		for front_index in 3:
			house.roof_style = roof_index
			house.front_style = front_index
			var texture: Texture2D = house.facade_texture()
			check(texture.get_size() == Vector2(176, 160), "Facade fits the playable shell")
			combinations[texture.resource_path] = true
	check(combinations.size() == 9, "Every roof and front combination has its own texture")
	house.use_facade_kit = false
	check(house.facade_texture() == original, "Turning off the kit restores the original facade")
	house.use_facade_kit = true
	house.roof_style = 2
	house.front_style = 1
	for i in 2:
		var person = load("res://world/resident_spec.gd").new()
		person.resident_id = ["ren_north", "ren_south"][i]
		person.display_name = "Ren"
		person.bed_id = ["bed", "futon"][i]
		person.appearance = 0
		house.residents.append(person)
	town.add_child(house)
	for y in range(12, 21):
		for x in range(44, 57):
			town.get_node("Ground").set_cell(Vector2i(x, y), 0, Vector2i.ZERO)
	root.add_child(scene)
	for i in 3: await process_frame
	var error := scene.find_child("TownError", true, false) as Label
	if error:
		push_error(error.text)
		quit(1)
		return
	var roof := scene.get_node("pine_house") as Sprite2D
	check(roof.texture == house.facade_texture(), "Runtime and editor use the same custom facade")
	check(roof.texture != house.facade_art, "Kit overrides the preset without clearing the old facade")
	var event: InputEventKey = InputMap.action_get_events("observe")[0].duplicate()
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)
	await process_frame
	for key in ["Aki", "Mio", "Hana", "Sachi", "Resident_ren_north"]:
		(scene.find_child(key + "Switch", true, false) as Button).pressed.emit()
		await process_frame
	for id in ["ren_north", "ren_south"]:
		var key := "Resident_" + str(id)
		var sprite := scene.get_node(key) as Sprite2D
		check(sprite.visible and sprite.texture != null, "Show both residents in the cutaway")
		var panel := scene.find_child(key + "Inspector", true, false) as Control
		check(panel.visible == (id == "ren_south"), "Inspect residents by identity, not display name")
	check((scene.find_child("FollowResident_ren_south", true, false) as Button).text.contains("Ren"),
		"Use the display name on the follow button")
	(scene.find_child("SaveGame", true, false) as Button).pressed.emit()
	await process_frame
	var path := "user://household-test-%d.json" % OS.get_process_id()
	var saved: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(path))
	DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	check(saved.Residents.size() == 6, "Save the entire six-person roster")
	var stock := 0
	for item in saved.World.Items:
		if item.Owner in ["ren_north", "ren_south"]: stock += 1
	check(stock == 11, "Two cups and nine individual meals")
	if not failed: print("Engawa move in passed")
	quit(1 if failed else 0)
