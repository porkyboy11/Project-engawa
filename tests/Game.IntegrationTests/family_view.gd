extends SceneTree
## 5.4 presentation probe: the resident inspector (stage, age, occupation,
## household names, family and care ties), a non-Mio child assigned a bed with
## a recoloured child sprite fallback, and the original four's preserved titles,
## lines and appearances. Run from the repository root:
##   godot --headless --path src/Game --script ../../tests/Game.IntegrationTests/family_view.gd -- --check-bindings

const HOUSE_PRESET := "res://world/presets/seaside_house.tscn"
const RESIDENT_SCRIPT := "res://world/resident_spec.gd"
const MIO_ART := "res://assets/original/seaside/mio.png"
const AKI_ART := "res://assets/original/seaside/aki.png"

var failed := false
var scene: Node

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
	await process_frame

func press(node_name: String) -> void:
	var button := scene.find_child(node_name, true, false) as Button
	check(button != null, "Missing button %s" % node_name)
	if button != null:
		button.pressed.emit()
		await process_frame

func make_resident(id: String, display: String, bed: String, stage: String, age: int, occupation: String) -> Resource:
	var person: Resource = (load(RESIDENT_SCRIPT) as Script).new()
	person.set("resident_id", id)
	person.set("display_name", display)
	person.set("bed_id", bed)
	person.set("appearance", 0)
	person.set("interest", "garden")
	person.set("hunger", 30)
	person.set("thirst", 35)
	person.set("life_stage", stage)
	person.set("age", age)
	person.set("occupation", occupation)
	return person

func family_tie_script() -> Script:
	for entry in ProjectSettings.get_global_class_list():
		if String(entry.get("class", "")) == "FamilyTie":
			return load(String(entry.get("path", ""))) as Script
	var folder := DirAccess.open("res://world")
	if folder != null:
		for file_name in folder.get_files():
			if file_name.ends_with(".gd") and file_name.contains("tie"):
				return load("res://world/" + file_name) as Script
	return null

func add_tie(town: Node, from_id: String, kind: String, to_id: String) -> bool:
	var tie_script := family_tie_script()
	if tie_script == null:
		return false
	var tie: Resource = tie_script.new()
	tie.set("from_id", from_id)
	tie.set("kind", kind)
	tie.set("to_id", to_id)
	var ties = town.get("family_ties")
	if not (ties is Array):
		return false
	ties.append(tie)
	return true

func panel_visible(resident_key: String) -> bool:
	var panel := scene.find_child(resident_key + "Inspector", true, false) as Control
	return panel != null and panel.visible

func switch_to(resident_key: String, label: String) -> void:
	for attempt in 12:
		if panel_visible(resident_key):
			return
		var pressed := false
		for node in scene.find_children("*Switch", "Button", true, false):
			var button := node as Button
			if button != null and button.is_visible_in_tree():
				button.pressed.emit()
				await process_frame
				pressed = true
				break
		if not pressed:
			break
	check(panel_visible(resident_key), "Could not cycle the inspector to %s" % label)

func run() -> void:
	scene = (load("res://scenes/movement_sandbox.tscn") as PackedScene).instantiate()
	scene.set("PlayerAppearance", 0)
	scene.set("NeighbourAppearance", 0)
	var town := scene.get_node("Town")
	var house: Node2D = (load(HOUSE_PRESET) as PackedScene).instantiate() as Node2D
	house.name = "FamilyHouse"
	house.set("room_id", "family_house")
	house.position = Vector2(46, 12) * 32
	house.set("starting_food", 8)
	# The child sleeps in the bed and the adult in the futon, so nothing here
	# can pass by assuming a child gets a futon.
	house.residents.append(make_resident("yui", "Yui", "futon", "adult", 34, "Baker"))
	house.residents.append(make_resident("ren", "Ren", "bed", "child", 8, ""))
	town.add_child(house)
	for y in range(12, 21):
		for x in range(44, 57):
			town.get_node("Ground").set_cell(Vector2i(x, y), 0, Vector2i.ZERO)
	check(add_tie(town, "yui", "parent", "ren"), "Town accepts a parent tie from Yui to Ren")
	check(add_tie(town, "yui", "caregiver", "ren"), "The same adult can also be a caregiver")
	check(add_tie(town, "hana", "caregiver", "ren"), "Town accepts a non-parent caregiver tie from Hana to Ren")
	root.add_child(scene)
	current_scene = scene
	for i in 3: await process_frame
	var error := scene.find_child("TownError", true, false) as Label
	if error != null:
		check(false, "Town with authored family did not compile: " + error.text)
		quit(1)
		return

	# Originals keep their unique titles, lines, mug knowledge and appearances.
	await key("observe")
	var aki_title := scene.find_child("ResidentTitle", true, false) as Label
	var aki_report := scene.find_child("ResidentReport", true, false) as Label
	check(aki_title != null and aki_title.text.contains("MIO'S FATHER"), "Aki keeps his original title")
	check(aki_report != null and aki_report.text.contains("Coral mug") and aki_report.text.contains("Home table"),
		"Aki keeps the coral-mug lines")
	if aki_report != null:
		check(aki_report.text.contains("Adult"), "Aki's inspector shows his life stage:\n" + aki_report.text)
		check(aki_report.text.contains("Household: Aki, Mio"), "Aki's inspector lists his household members:\n" + aki_report.text)
		check(aki_report.text.contains("parent of Mio") and aki_report.text.contains("caregiver for Mio"),
			"Aki's inspector lists the authored parent and caregiver ties:\n" + aki_report.text)
		check(not aki_report.text.contains("Yui") and not aki_report.text.contains("Ren,") and not aki_report.text.contains("Baker"),
			"Aki's inspector ignores unrelated authored residents:\n" + aki_report.text)

	await press("AkiSwitch")
	var mio_title := scene.find_child("MioTitle", true, false) as Label
	var mio_report := scene.find_child("MioReport", true, false) as Label
	check(mio_title != null and mio_title.text.contains("AKI'S DAUGHTER"), "Mio keeps her original title")
	check(mio_report != null and mio_report.text.contains("Child") and mio_report.text.contains("Household: Aki, Mio"),
		"Mio's inspector shows her child stage and household:\n" + (mio_report.text if mio_report else "missing"))
	if mio_report != null:
		check(mio_report.text.contains("child of Aki") and mio_report.text.contains("cared for by Aki"),
			"Mio's page shows both ties from her own side:\n" + mio_report.text)
		check(not mio_report.text.contains("Yui") and not mio_report.text.contains("Baker"), "Mio does not acquire the new household")

	await switch_to("Resident_yui", "Yui")
	var yui_title := scene.find_child("Resident_yuiTitle", true, false) as Label
	var yui_report := scene.find_child("Resident_yuiReport", true, false) as Label
	check(yui_title != null and yui_title.text.contains("YUI") and yui_title.text.contains("FAMILY HOUSE"),
		"An adult parent gets a home title, got: %s" % (yui_title.text if yui_title != null else "missing"))
	if yui_title != null:
		check(not yui_title.text.contains("AKI") and not yui_title.text.contains("DAUGHTER"), "No Aki or daughter label leaks onto Yui")
	check(yui_report != null and yui_report.text.contains("Adult") and yui_report.text.contains("Age 34") and
		yui_report.text.contains("Baker"), "Inspector shows authored adult stage, age and occupation:\n" + (yui_report.text if yui_report != null else "missing"))
	if yui_report != null:
		check(yui_report.text.contains("Household: Yui, Ren"), "Inspector lists membership names:\n" + yui_report.text)
		check(yui_report.text.contains("Ties") and yui_report.text.contains("parent of Ren"),
			"Parent tie appears on the parent's page:\n" + yui_report.text)
		check(not yui_report.text.contains("Hana") and not yui_report.text.contains("Coral mug") and not yui_report.text.contains("Age 0"),
			"Yui's inspector shows no unrelated ties, mug knowledge or unset age:\n" + yui_report.text)

	await switch_to("Resident_ren", "Ren")
	var ren_title := scene.find_child("Resident_renTitle", true, false) as Label
	var ren_report := scene.find_child("Resident_renReport", true, false) as Label
	check(ren_title != null and ren_title.text.contains("REN") and ren_title.text.contains("YUI'S CHILD"),
		"A new child's title comes from their actual parent, got: %s" % (ren_title.text if ren_title != null else "missing"))
	if ren_title != null:
		check(not ren_title.text.contains("AKI") and not ren_title.text.contains("DAUGHTER"), "A non-Mio child is never labelled Aki's daughter")
	check(ren_report != null and ren_report.text.contains("Child") and ren_report.text.contains("Age 8"),
		"Inspector shows the child's stage and age:\n" + (ren_report.text if ren_report != null else "missing"))
	if ren_report != null:
		check(ren_report.text.contains("Household: Yui, Ren"), "Child's inspector lists the household by compiled names:\n" + ren_report.text)
		check(ren_report.text.contains("Ties") and ren_report.text.contains("child of Yui") and ren_report.text.contains("cared for by Hana"),
			"Child's page shows the parent tie and the non-parent caregiver tie:\n" + ren_report.text)
		check(not ren_report.text.contains("Aki") and not ren_report.text.contains("Mio") and not ren_report.text.contains("Sachi") and
			not ren_report.text.contains("futon") and not ren_report.text.contains("Futon"),
			"A new child's inspector has no Aki/Mio or futon assumptions:\n" + ren_report.text)
		check(not ren_report.text.contains("Age 0") and not ren_report.text.contains("Baker"),
			"Unset occupation and zero age are omitted:\n" + ren_report.text)

	# Sprite fallbacks: the new child uses the child silhouette, recoloured,
	# while the adult newcomer uses the adult silhouette and originals are intact.
	var ren_sprite := scene.get_node_or_null("Resident_ren") as Sprite2D
	var yui_sprite := scene.get_node_or_null("Resident_yui") as Sprite2D
	var mio_sprite := scene.get_node_or_null("Mio") as Sprite2D
	var aki_sprite := scene.get_node_or_null("Aki") as Sprite2D
	check(ren_sprite != null and ren_sprite.texture != null, "New child has a sprite texture")
	if ren_sprite != null and yui_sprite != null and mio_sprite != null and aki_sprite != null and ren_sprite.texture != null:
		var mio_source := (load(MIO_ART) as Texture2D).get_image()
		var aki_source := (load(AKI_ART) as Texture2D).get_image()
		check(mio_source.get_used_rect() != aki_source.get_used_rect(), "Child and adult silhouettes differ in the source art")
		var ren_image := ren_sprite.texture.get_image()
		check(ren_image.get_used_rect() == mio_source.get_used_rect(), "New child falls back to the child silhouette, not adult artwork")
		check(yui_sprite.texture.get_image().get_used_rect() == aki_source.get_used_rect(), "Authored adult uses the adult silhouette")
		var dress_recoloured := false
		for y in mio_source.get_height():
			for x in mio_source.get_width():
				var pixel := mio_source.get_pixel(x, y)
				if pixel.a > 0.0 and pixel.to_rgba32() == 0xffce51ff and ren_image.get_pixel(x, y).to_rgba32() != 0xffce51ff:
					dress_recoloured = true
		check(dress_recoloured, "New child's dress is recoloured to their own appearance")
		check(mio_sprite.texture == load(MIO_ART), "Original Mio keeps her unmodified sprite")
		check(aki_sprite.texture == load(AKI_ART), "Original Aki keeps his unmodified sprite")
		check(yui_sprite.texture != aki_sprite.texture, "Authored adult is recoloured rather than reusing Aki's exact colours")

	if not failed:
		print("Engawa family view passed")
	quit(1 if failed else 0)
