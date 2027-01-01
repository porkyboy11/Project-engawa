@tool
extends EditorPlugin
## In a disposable project copy, register this script as a second editor
## plugin and start Godot with --headless --editor. Exits with test status.

const RULES := preload("res://addons/engawa/placement.gd")
const EDITS := preload("res://addons/engawa/scene_edits.gd")
const TOWN_SCENE := "res://world/town.tscn"
const HOUSE_PRESET := "res://world/presets/seaside_house.tscn"
const PLUGIN_SCRIPT := "res://addons/engawa/plugin.gd"
const CHAIR := 6
const BENCH := 7
const PARTITION := 5

var _failed := false


func _enter_tree() -> void:
	_run.call_deferred()


func _run() -> void:
	await get_tree().process_frame
	EditorInterface.open_scene_from_path(TOWN_SCENE)
	EditorInterface.set_main_screen_editor("2D")
	for i in 12:
		await get_tree().process_frame
	var town := EditorInterface.get_edited_scene_root() as Node2D
	var plugin := _find_builder(get_tree().root)
	if town == null or town.scene_file_path != TOWN_SCENE or plugin == null:
		_check(false, "Load Town and Engawa Build & Buy")
		get_tree().quit(1)
		return
	var first := load("res://world/cottage.tscn").instantiate() as Node2D
	first.name = "BuilderTestHouse"
	first.position = Vector2(-40, 4) * RULES.CELL
	town.add_child(first)
	first.owner = town
	var second := load("res://world/presets/seaside_house.tscn").instantiate(PackedScene.GEN_EDIT_STATE_INSTANCE) as Node2D
	second.name = "BuilderTestPrefab"
	second.position = Vector2(-28, 4) * RULES.CELL
	town.add_child(second)
	second.owner = town
	var history := get_undo_redo().get_history_undo_redo(get_undo_redo().get_object_history_id(town))
	var inside := Rect2i(1, 1, 1, 1)
	var west := Vector2i(-90, 4)
	var water := west + Vector2i.LEFT
	var ground := town.get_node("Ground") as TileMapLayer
	ground.set_cell(west, 0, Vector2i.ZERO)
	ground.set_cell(water, 0, Vector2i(3, 0))
	_check(RULES.snap(Vector2(-0.2, 31.0)) == Vector2i(-1, 0), "Negative pointer coordinates floor-snap")
	_check(RULES.size(BENCH, 1) == Vector2i(1, 2), "Odd facings swap dimensions")
	_check(RULES.rotate_offset(Vector2i(0, 1), Vector2i(2, 1)) == Vector2i(-1, 0), "Rotate top-left port offsets")
	_check(RULES.evaluate(town, town, Rect2i(water, Vector2i.ONE), CHAIR, RULES.AUTO_OFFSET).verdict == RULES.Verdict.IMPOSSIBLE, "Reject actual painted water")
	_check(RULES.evaluate(town, town, Rect2i(west + Vector2i.UP, Vector2i.ONE), CHAIR, RULES.AUTO_OFFSET).verdict == RULES.Verdict.IMPOSSIBLE, "Reject void inside expanded bounds")
	_check(RULES.evaluate(town, town, Rect2i(west, Vector2i.ONE), CHAIR, RULES.AUTO_OFFSET).verdict != RULES.Verdict.IMPOSSIBLE, "Allow negative painted ground")
	var blocked := RULES.evaluate(town, first, Rect2i(first.entrance_cell() + Vector2i.ONE, Vector2i.ONE), PARTITION, RULES.AUTO_OFFSET)
	_check(blocked.verdict == RULES.Verdict.ADVISORY, "Blocked entrance is advisory")
	_check(RULES.evaluate(town, first, Rect2i(0, 0, 1, 1), CHAIR, RULES.AUTO_OFFSET).verdict == RULES.Verdict.IMPOSSIBLE, "Reject the house shell")

	plugin.make_bottom_panel_item_visible(plugin._panel)
	plugin._enabled.button_pressed = true
	await get_tree().process_frame
	_check(plugin._active() and plugin._catalog.item_count == 12, "Load the Furnish catalog")
	for index in plugin._catalog.item_count:
		_check(plugin._catalog.get_item_icon(index) != null, "Thumbnail for " + plugin._catalog.get_item_text(index))
	for type in 12:
		for facing in 4:
			var image := RULES.texture(type, facing)
			var size := RULES.size(type, facing) * 16
			_check(image != null and image.get_width() == size.x and image.get_height() >= size.y,
				"Native art covers the footprint: %s (%d)" % [RULES.kind(type), facing])
	_check(RULES.evaluate(town, first, inside, 11, Vector2i.DOWN).verdict == RULES.Verdict.VALID,
		"An indoor fountain uses the same placement rules")
	plugin._search.text = "seating"
	plugin._populate_catalog()
	_check(plugin._catalog.item_count == 2, "Search by category name")
	plugin._search.clear()
	plugin._arm(CHAIR, 0, RULES.AUTO_OFFSET, "Test chair")
	_forward_click(plugin, first.to_global(Vector2(inside.position * RULES.CELL) + Vector2(16, 16)))
	var item := first.get_node_or_null("chair") as Node2D
	if item == null:
		_check(false, "Click places an owned furnishing")
		get_tree().quit(1)
		return
	_check(item.owner == town and item.position == Vector2(32, 32) and item.object_id == "chair", "Place with parent-relative position, owner and stable ID")
	_check(RULES.evaluate(town, first, inside, CHAIR, RULES.AUTO_OFFSET).verdict == RULES.Verdict.IMPOSSIBLE, "Reject an occupied footprint")
	history.undo()
	_check(item.get_parent() == null, "Undo placement")
	history.redo()
	_check(item.owner == town and item.get_parent() == first, "Redo placement restores owner")

	_check(EDITS.move(get_undo_redo(), town, item, town, west, 1, RULES.AUTO_OFFSET, "Move test chair"), "Move indoors to outdoors")
	_check(item.get_parent() == town and item.object_id == "chair" and item.object_label == "Test chair" and item.facing == 1, "Outdoor move keeps ID, label and facing")
	history.undo()
	_check(item.get_parent() == first and item.position == Vector2(32, 32) and item.facing == 0, "Undo restores interior and original direction")
	history.redo()
	_check(item.get_parent() == town and item.position == Vector2(west * RULES.CELL), "Redo restores negative outdoor position")
	plugin._sample()
	_forward_click(plugin, Vector2(west * RULES.CELL) + Vector2(16, 16))
	_check(plugin._mode == plugin.Mode.PLACE and plugin._type == CHAIR and plugin._facing == 1, "Eyedropper copies template and facing")
	var paint_start := first.to_global(Vector2(48, 80))
	var paint_end := first.to_global(Vector2(144, 80))
	_forward_button(plugin, paint_start, MOUSE_BUTTON_LEFT, true, true)
	var motion := InputEventMouseMotion.new()
	motion.position = plugin._canvas_transform() * paint_end
	motion.shift_pressed = true
	motion.button_mask = MOUSE_BUTTON_MASK_LEFT
	plugin._forward_canvas_gui_input(motion)
	_forward_button(plugin, paint_end, MOUSE_BUTTON_LEFT, false, true)
	_check(first._furniture_children().size() == 4 and plugin._mode == plugin.Mode.PLACE, "Shift drag fills skipped cells and repeats")
	history.undo()
	_check(first._furniture_children().is_empty(), "Undo the entire paint stroke at once")
	history.redo()
	_check(first._furniture_children().size() == 4, "Redo the entire paint stroke")
	_forward_button(plugin, paint_end, MOUSE_BUTTON_RIGHT, true)
	_check(plugin._mode == plugin.Mode.INSPECT, "Right-click cancels placement")
	_forward_click(plugin, paint_start)
	plugin._duplicate()
	_forward_click(plugin, first.to_global(Vector2(48, 144)))
	var duplicate := first.get_node_or_null("chair_5") as Node2D
	_check(duplicate != null and duplicate.facing == 1, "Duplicate gets a fresh ID and keeps direction")
	plugin._delete()
	_check(duplicate != null and duplicate.get_parent() == null, "Delete a catalog duplicate")
	history.undo()
	_check(duplicate != null and duplicate.owner == town and duplicate.get_parent() == first, "Undo restores the duplicate")
	plugin._arm(CHAIR, 0, RULES.AUTO_OFFSET, "")
	_forward_button(plugin, first.to_global(Vector2(48, 176)), MOUSE_BUTTON_LEFT, true, true)
	var escape := InputEventKey.new()
	escape.keycode = KEY_ESCAPE
	escape.pressed = true
	plugin._forward_canvas_gui_input(escape)
	_forward_button(plugin, first.to_global(Vector2(48, 176)), MOUSE_BUTTON_LEFT, false, true)
	_check(first._furniture_children().size() == 5 and plugin._mode == plugin.Mode.INSPECT, "Escape discards an unfinished paint stroke")

	var inherited := second.get_node("pot") as Node2D
	var source_path := second.scene_file_path
	var prior_position := inherited.position
	EDITS.move(get_undo_redo(), town, inherited, second, RULES.item_cell(inherited), 1, RULES.AUTO_OFFSET, "Rotate prefab pot")
	_check(town.is_editable_instance(second) and inherited.facing == 1, "Edit original prefab furniture")
	_check(_repack(town, "BuilderTestPrefab/pot").facing == 1, "Prefab property override survives repacking")
	history.undo()
	_check(not town.is_editable_instance(second) and inherited.facing == 0, "Undo restores prefab editability")
	EDITS.move(get_undo_redo(), town, inherited, first, Vector2i(2, 2), 0, RULES.AUTO_OFFSET, "Move prefab pot")
	_check(inherited.get_parent() == first and inherited.object_id == "pot" and second.scene_file_path.is_empty(), "Move a prefab original between houses")
	var reloaded := _repack(town, "BuilderTestPrefab/pot")
	_check(reloaded == null, "Moved original does not reappear after packing")
	history.undo()
	_check(second.scene_file_path == source_path and inherited.owner == second and inherited.position == prior_position, "Undo restores the prefab and ownership")
	EDITS.erase(get_undo_redo(), town, inherited)
	_check(inherited.get_parent() == null and _repack(town, "BuilderTestPrefab/pot") == null, "Delete an original prefab item persistently")
	history.undo()
	_check(inherited.owner == second and inherited.get_parent() == second and second.scene_file_path == source_path, "Undo restores deleted prefab item")
	var player := town.get_node("PlayerCottage")
	_check(not RULES.removal_issue(town, player.get_node("bed")).is_empty(), "Keep core household identity")
	# Exercise Godot's actual event routing. Calling _forward_canvas_gui_input
	# directly cannot detect a plugin that draws but never receives clicks.
	for target in [town.get_node("Ground"), null]:
		plugin._enabled.button_pressed = false
		EditorInterface.edit_node(target)
		if target == null: EditorInterface.get_selection().clear()
		for i in 4: await get_tree().process_frame
		plugin.make_bottom_panel_item_visible(plugin._panel)
		plugin._search.text = "bench"
		plugin._populate_catalog()
		for i in 4: await get_tree().process_frame
		var catalog: ItemList = plugin._catalog
		await _gui_click(catalog.get_global_transform_with_canvas() * catalog.get_item_rect(0).get_center())
		_check(plugin._active() and plugin._type == BENCH, "Click Bench in the catalogue")
		var canvas: Control = plugin._overlay
		if canvas == null:
			_check(false, "Build & Buy canvas is active")
			break
		var before: int = town.outdoor_objects().size()
		# The headless editor can have only a narrow strip of visible canvas.
		var at := canvas.size * 0.5
		var cell := RULES.snap(plugin._canvas_transform().affine_inverse() * at)
		for dx in 2:
			ground.set_cell(cell + Vector2i(dx, 0), 0, Vector2i.ZERO)
			town.get_node("Garden").erase_cell(cell + Vector2i(dx, 0))
		await _gui_click(canvas.get_global_transform_with_canvas() * at)
		_check(town.outdoor_objects().size() == before + 1, "Viewport click places the bench instead of selecting Ground")
		if town.outdoor_objects().size() > before: history.undo()
	await _test_family_ties_and_roster(plugin, town, history)
	await _test_autocomplete(plugin, town, second, history)
	if not _failed:
		print("Engawa Build & Buy editor integration passed")
	get_tree().quit(1 if _failed else 0)


func _family_spec(id: String, display: String, bed: String, stage: String, age: int, occupation: String, vary_leisure := false, vary_needs := false) -> ResidentSpec:
	var spec := ResidentSpec.new()
	spec.resident_id = id
	spec.display_name = display
	spec.bed_id = bed
	spec.life_stage = stage
	spec.age = age
	spec.occupation = occupation
	spec.vary_leisure = vary_leisure
	spec.vary_needs = vary_needs
	return spec


func _family_house(town: Node, node_name: String, cell: Vector2i, food: int, specs: Array) -> Node2D:
	var house := (load(HOUSE_PRESET) as PackedScene).instantiate() as Node2D
	house.name = node_name
	house.position = Vector2(cell * RULES.CELL)
	town.add_child(house)
	house.owner = town
	house.set("starting_food", food)
	for spec in specs:
		house.residents.append(spec)
	return house


func _family_option(picker: OptionButton, value: String) -> bool:
	for index in picker.item_count:
		if String(picker.get_item_metadata(index)) == value:
			picker.select(index)
			picker.item_selected.emit(index)
			return true
	return false


func _family_select(tool: EditorInspectorPlugin, from_id: String, kind: String, to_id: String) -> bool:
	var from_ok := _family_option(tool._from_picker, from_id)
	var kind_ok := _family_option(tool._kind_picker, kind)
	var to_ok := _family_option(tool._to_picker, to_id)
	return from_ok and kind_ok and to_ok


func _family_meta(picker: OptionButton) -> Array:
	var values := []
	for index in picker.item_count:
		values.append(String(picker.get_item_metadata(index)))
	return values


func _test_family_ties_and_roster(plugin: EditorPlugin, town: Node, history: UndoRedo) -> void:
	# Two households for the census: a low-pantry family with a child and a
	# friend's home with one free bed. Built-in homes stay in the roster.
	var family_home := _family_house(town, "BuilderFamilyHome", Vector2i(46, 24), 2, [
		_family_spec("yui", "Yui", "bed", "adult", 36, "Baker", true, false),
		_family_spec("taro", "Taro", "futon", "child", 8, ""),
	])
	var friend_home := _family_house(town, "BuilderFriendHome", Vector2i(58, 24), 18, [
		_family_spec("ren", "Ren", "bed", "adult", 40, "Fisher"),
	])
	_check(family_home.resolved_room_id() == "builder_family_home" and friend_home.resolved_room_id() == "builder_friend_home", "Family probe uses explicit automatic room IDs")
	_check(town.family_ties.is_empty(), "Stock town starts without authored family ties")
	plugin._enabled.button_pressed = false
	EditorInterface.edit_node(town)
	for i in 6: await get_tree().process_frame
	var tool: EditorInspectorPlugin = plugin._town_inspector
	var panel := EditorInterface.get_inspector().find_child("FamilyTiesPanel", true, false) as VBoxContainer
	_check(tool != null and panel != null and tool._panel == panel, "Family ties picker and census are registered in the Town inspector")
	if panel == null or tool == null:
		return
	_check(panel.find_child("TieFrom", true, false) is OptionButton and panel.find_child("TieTo", true, false) is OptionButton and panel.find_child("AddTie", true, false) is Button, "Town inspector exposes dropdowns and the add button")
	# Built-in ties: always visible, read-only, no remove controls.
	_check(tool._builtin_rows.get_child_count() == 3, "Three built-in ties are listed for the stock town")
	_check(tool._builtin_rows.find_children("*", "Button", true, false).is_empty(), "Built-in ties have no remove button")
	var builtin_text := ""
	for label in tool._builtin_rows.get_children():
		builtin_text += label.text + "\n"
	_check(builtin_text.contains("Aki") and builtin_text.contains("parent of") and builtin_text.contains("Mio"), "Built-in parent tie is shown read-only")
	_check(builtin_text.contains("caregiver for"), "Built-in caregiver tie is shown separately from parent")
	_check(builtin_text.contains("Sachi") and builtin_text.contains("grandparent of") and builtin_text.contains("Hana"), "Built-in Sachi → Hana grandparent tie is shown read-only")
	# Pickers: name · home · ID, stable core-first order, player excluded.
	var from_picker: OptionButton = tool._from_picker
	var to_picker: OptionButton = tool._to_picker
	var kind_picker: OptionButton = tool._kind_picker
	_check(_family_meta(from_picker) == ["neighbour", "mio", "hana", "sachi", "yui", "taro", "ren"], "Resident picker order is core first, then cottages in Town order, got %s" % [_family_meta(from_picker)])
	_check(_family_meta(to_picker) == _family_meta(from_picker), "From and To use the same resident ordering")
	_check(_family_meta(kind_picker) == ["parent", "grandparent", "sibling", "partner", "caregiver"], "Link dropdown lists the five supported kinds")
	var aki_index := _family_meta(from_picker).find("neighbour")
	var yui_index := _family_meta(from_picker).find("yui")
	_check(from_picker.get_item_text(aki_index) == "Aki · next_door · neighbour", "Picker names the person, home and stable ID, got %s" % from_picker.get_item_text(aki_index))
	_check(from_picker.get_item_text(yui_index) == "Yui · builder_family_home · yui", "Authored picker names the person, home and stable ID, got %s" % from_picker.get_item_text(yui_index))
	_check(not ("traveller" in _family_meta(from_picker)), "Player is excluded from family tie pickers")
	_check(kind_picker.get_item_text(1) == "grandparent of" and kind_picker.get_item_text(4) == "caregiver for", "Kind labels use readable wording")
	# Census before authored ties: 4 built-in residents, 2 occupied homes.
	var census: Label = tool._census_label
	_check(census.text.contains("7 residents (player excluded)") and census.text.contains("4 occupied homes"), "Census counts residents excluding the player and occupied homes, got %s" % census.text)
	_check(census.text.contains("7 of 8 beds assigned (1 free)") and census.text.contains("0 authored + 3 built-in ties"), "Census counts beds, free beds and ties, got %s" % census.text)
	_check(census.text.contains("Yui · adult, age 36, Baker · id yui · bed bed · leisure varies"), "Census shows stage, age, occupation and opt-in variation, got %s" % census.text)
	_check(census.text.contains("Taro · child, age 8 · id taro · bed futon"), "Census shows a non-Mio child with its assigned bed")
	_check(census.text.contains("Sachi · elder"), "Census uses the built-in elder stage for Sachi")
	_check(census.text.contains("beds 1/2 assigned, 1 free") and census.text.contains("pantry 18 meals ≈ 6.0 days (authored)"), "Census estimates pantry coverage and free beds without filling them")
	_check(census.text.contains("pantry 2 meals ≈ 0.3 days") and census.text.contains("Advisory:") and census.text.contains("BuilderFamilyHome (builder_family_home) · Yui, Taro"), "Census flags low pantry with the home, people and estimate")
	_check(census.text.contains("Dependent 'Taro'") and census.text.contains("has no caregiver in the same home"), "Dependent without a local caregiver gets an advisory")
	# Cross-home parent with reverse wording, added through the real inspector.
	_check(_family_select(tool, "ren", "parent", "taro"), "Select Ren → parent of → Taro")
	_check(not tool._add_button.disabled, "Cross-home parent tie is allowed")
	_check(tool._preview.text.contains("Ren → parent of → Taro"), "Preview shows forward wording, got %s" % tool._preview.text)
	_check(tool._preview.text.contains("Reverse: Taro → child of → Ren"), "Preview shows reverse wording before committing, got %s" % tool._preview.text)
	tool._add_button.pressed.emit()
	_check(town.family_ties.size() == 1 and town.family_ties[0].from_id == "ren" and town.family_ties[0].kind == "parent" and town.family_ties[0].to_id == "taro", "Add tie stores one authored fact on Town")
	_check(tool._status_label.text.contains("Added"), "Add tie reports the added fact")
	_check(tool._census_label.text.contains("1 authored + 3 built-in ties"), "Census updates after adding a tie")
	_check(tool._census_label.text.contains("has no caregiver in the same home"), "A cross-home parent does not remove the local caregiver advisory")
	history.undo()
	await get_tree().process_frame
	_check(town.family_ties.is_empty() and tool._census_label.text.contains("0 authored + 3 built-in ties"), "Undo removes the added tie and refreshes the census")
	history.redo()
	await get_tree().process_frame
	_check(town.family_ties.size() == 1 and town.family_ties[0].from_id == "ren" and town.family_ties[0].to_id == "taro", "Redo restores the authored tie")
	_check(tool._authored_rows.find_child("RemoveTie0", true, false) is Button, "Authored tie gets a remove button")
	# Same-home caregiver (non-parent) clears Taro's advisory.
	_check(_family_select(tool, "yui", "caregiver", "taro") and not tool._add_button.disabled, "A separate non-parent caregiver tie is allowed")
	tool._add_button.pressed.emit()
	_check(town.family_ties.size() == 2 and town.family_ties[1].kind == "caregiver", "Caregiver is stored as its own fact")
	_check(tool._census_label.text.contains("2 authored + 3 built-in ties") and not tool._census_label.text.contains("has no caregiver in the same home"), "Same-home caregiver clears the dependent advisory")
	_check(tool._preview.text.contains("Reverse: Taro → cared for by → Yui"), "Caregiver preview reads back as cared for by, got %s" % tool._preview.text)
	# Symmetric partner, reverse duplicate and wording.
	_check(_family_select(tool, "yui", "partner", "ren") and not tool._add_button.disabled, "Partner tie between the two homes is allowed")
	_check(tool._preview.text.contains("Yui → partner of → Ren") and tool._preview.text.contains("Reads the same both ways"), "Symmetric partner preview states it reads the same both ways")
	tool._add_button.pressed.emit()
	_check(town.family_ties.size() == 3, "Partner is stored once")
	_check(_family_select(tool, "ren", "partner", "yui"), "Select the reversed partner pair")
	_check(tool._add_button.disabled and tool._preview.text.contains("duplicates an earlier partner tie"), "Reversed symmetric duplicate is rejected, got %s" % tool._preview.text)
	tool._add_button.pressed.emit()
	_check(town.family_ties.size() == 3, "Rejected duplicate does not change Town")
	# Duplicate built-in, self link, grandparent wording, cycle and role conflicts.
	_check(_family_select(tool, "neighbour", "parent", "mio"), "Select the built-in parent pair")
	_check(tool._add_button.disabled and tool._preview.text.contains("duplicates the built-in parent tie"), "Duplicate of a built-in tie is rejected, got %s" % tool._preview.text)
	tool._add_button.pressed.emit()
	_check(town.family_ties.size() == 3, "Built-in duplicate is not committed")
	_check(_family_select(tool, "yui", "parent", "yui"), "Select a self link")
	_check(tool._add_button.disabled and tool._preview.text.contains("cannot be linked to themselves"), "Self link is rejected")
	_check(_family_select(tool, "sachi", "grandparent", "hana"), "Select Sachi → grandparent of → Hana")
	_check(tool._add_button.disabled and tool._preview.text.contains("Reverse: Hana → grandchild of → Sachi"), "Grandparent preview shows grandchild reverse wording, got %s" % tool._preview.text)
	_check(_family_select(tool, "taro", "parent", "ren"), "Select a reversed ancestry pair")
	_check(tool._add_button.disabled and tool._preview.text.contains("ancestry cycle"), "Ancestry cycle is rejected, got %s" % tool._preview.text)
	_check(_family_select(tool, "yui", "parent", "ren"), "Select a parent link between partners")
	_check(tool._add_button.disabled and tool._preview.text.contains("incompatible roles") and tool._preview.text.contains("partner"), "Partner cannot also be a direct ancestor, got %s" % tool._preview.text)
	_check(_family_select(tool, "ren", "partner", "taro"), "Select a partner link between parent and child")
	_check(tool._add_button.disabled and tool._preview.text.contains("incompatible roles"), "Parent and child cannot also be partners, got %s" % tool._preview.text)
	_check(_family_select(tool, "taro", "sibling", "ren"), "Select a sibling link between parent and child")
	_check(tool._add_button.disabled and tool._preview.text.contains("incompatible roles"), "Parent and child cannot also be siblings, got %s" % tool._preview.text)
	_check(_family_select(tool, "yui", "partner", "taro"), "Select a partner link for a caregiver pair")
	_check(tool._add_button.disabled and tool._preview.text.contains("caregiver"), "Caregiver pair cannot also be partners, got %s" % tool._preview.text)
	_check(_family_select(tool, "taro", "caregiver", "yui"), "Select a child as caregiver")
	_check(tool._add_button.disabled and tool._preview.text.contains("adult or elder caregiver"), "Child cannot be a caregiver, got %s" % tool._preview.text)
	_check(_family_select(tool, "ren", "caregiver", "yui"), "Select an adult as dependant")
	_check(tool._add_button.disabled and tool._preview.text.contains("child or teen dependant"), "Adult cannot be a caregiver's dependant, got %s" % tool._preview.text)
	# Remove an authored tie with the real button, then undo/redo it.
	var remove_first := tool._authored_rows.find_child("RemoveTie0", true, false) as Button
	_check(remove_first != null, "Authored row exposes RemoveTie0")
	if remove_first != null:
		remove_first.pressed.emit()
		_check(town.family_ties.size() == 2 and town.family_ties[0].from_id == "yui" and town.family_ties[0].kind == "caregiver", "Remove deletes the chosen authored tie")
		_check(tool._status_label.text.contains("Removed"), "Remove reports the deletion")
		history.undo()
		await get_tree().process_frame
		_check(town.family_ties.size() == 3 and town.family_ties[0].from_id == "ren" and town.family_ties[0].to_id == "taro", "Undo restores the removed tie")
		_check(tool._authored_rows.find_child("RemoveTie0", true, false) is Button, "Undo refreshes the authored rows")
		history.redo()
		await get_tree().process_frame
		_check(town.family_ties.size() == 2 and town.family_ties[0].kind == "caregiver", "Redo removes the tie again")
		history.undo()
		await get_tree().process_frame
		_check(town.family_ties.size() == 3 and tool._census_label.text.contains("3 authored + 3 built-in ties"), "Undo returns to three active authored ties")
	# A broken existing binding stays visible, is flagged as unresolved and can be removed.
	var broken := FamilyTie.new()
	broken.from_id = "ghost"
	broken.kind = "parent"
	broken.to_id = "yui"
	town.family_ties.append(broken)
	tool._refresh()
	_check(tool._authored_rows.get_child_count() == 4, "Broken tie stays listed for review")
	var broken_label := tool._authored_rows.find_child("TieText3", true, false) as Label
	_check(broken_label != null and broken_label.text.contains("ISSUE") and broken_label.text.contains("does not match any resident"), "Unresolved reference is flagged on its row, got %s" % (broken_label.text if broken_label else "missing"))
	_check(tool._census_label.text.contains("3 authored + 3 built-in ties") and tool._census_label.text.contains("Family tie 4:") and tool._census_label.text.contains("ghost"), "Census reports unresolved tie references without counting them")
	var remove_broken := tool._authored_rows.find_child("RemoveTie3", true, false) as Button
	if remove_broken != null:
		remove_broken.pressed.emit()
		_check(town.family_ties.size() == 3, "Broken tie can be removed")
		history.undo()
		await get_tree().process_frame
		_check(town.family_ties.size() == 4 and town.family_ties[3] == broken, "Undo restores the removed broken tie")
		history.redo()
		await get_tree().process_frame
		_check(town.family_ties.size() == 3, "Redo removes the broken tie again")
	# Age advisories are review notes only.
	friend_home.residents[0].age = 12
	tool._refresh()
	_check(tool._census_label.text.contains("parent 'Ren' (ren) (age 12) should be at least 12 years older than child 'Taro'"), "Implausible parent age gets an advisory, got %s" % tool._census_label.text)
	friend_home.residents[0].age = 40
	tool._refresh()
	# Ambiguous IDs are excluded from the picker and surface on the affected home/person/ties.
	friend_home.residents[0].resident_id = "yui"
	tool._refresh()
	var ambiguous_meta := _family_meta(tool._from_picker)
	_check(not ("yui" in ambiguous_meta) and not ("ren" in ambiguous_meta) and ambiguous_meta == ["neighbour", "mio", "hana", "sachi", "taro"], "Ambiguous IDs are not offered as tie endpoints, got %s" % [ambiguous_meta])
	_check(tool._census_label.text.contains("BuilderFriendHome") and tool._census_label.text.contains("Ren") and tool._census_label.text.contains("ID 'yui' is ambiguous: 2 residents"), "Ambiguity names the home and person")
	_check(tool._census_label.text.contains("ambiguous") and tool._census_label.text.contains("Family tie 1") and tool._census_label.text.contains("0 authored + 3 built-in ties"), "Ties bound to ambiguous IDs are flagged, not guessed")
	_check(tool._builtin_rows.get_child_count() == 3, "Ambiguous authored IDs do not hide built-in ties")
	friend_home.residents[0].resident_id = "Bad ID"
	tool._refresh()
	_check(_family_meta(tool._from_picker) == ["neighbour", "mio", "hana", "sachi", "yui", "taro"], "A resident with a bad ID is not offered as an endpoint")
	_check(tool._census_label.text.contains("needs a Resident ID") and tool._census_label.text.contains("Bad ID"), "Bad ID is surfaced with the home and person")
	friend_home.residents[0].resident_id = "ren"
	tool._refresh()
	_check(_family_meta(tool._from_picker) == ["neighbour", "mio", "hana", "sachi", "yui", "taro", "ren"] and tool._census_label.text.contains("3 authored + 3 built-in ties"), "Fixing the ID restores the roster and ties")
	_check(tool._builtin_rows.get_child_count() == 3 and tool._builtin_rows.find_children("*", "Button", true, false).is_empty(), "Built-in ties remain read-only after edits")
	plugin._enabled.button_pressed = false


func _test_autocomplete(plugin: EditorPlugin, town: Node, house: Node, history: UndoRedo) -> void:
	plugin._enabled.button_pressed = false
	EditorInterface.edit_node(house)
	for i in 6: await get_tree().process_frame
	var button := EditorInterface.get_inspector().find_child("ResidentAutocomplete", true, false) as Button
	_check(button != null, "Autocomplete is registered in the cottage inspector")
	if not button: return
	var tool: EditorInspectorPlugin = plugin._resident_inspector
	button.pressed.emit()
	await get_tree().process_frame
	var dialog: ConfirmationDialog = tool._dialog
	_check(dialog.size.y < 480 * EditorInterface.get_editor_scale(), "Preview and Apply fit a compact dialog")
	_check(dialog.visible and not dialog.get_ok_button().disabled, "Preview a new resident: " + tool._preview.text)
	var initial: Dictionary = tool._shown.duplicate()
	if initial.is_empty(): return
	tool._stage.select(0)
	tool._suggest_age.button_pressed = true
	_check(tool._shown.life_stage == "child" and tool._shown.age >= 5 and tool._shown.age <= 12, "Autocomplete suggests a stage-appropriate age")
	tool._stage.select(2)
	tool._suggest_age.button_pressed = false
	tool._another()
	_check(tool._shown.display_name != initial.display_name and house.residents.is_empty(), "Reroll without moving anyone in")
	dialog.hide()
	button.pressed.emit()
	_check(tool._shown == initial, "Cancelling leaves a stable suggestion")
	tool._name.text = "Mio"
	tool._name.text_changed.emit("Mio")
	_check(tool._shown.resident_id == "mio_2" and tool._shown.bed_id == "bed", "Respect reserved IDs and assign a real bed")
	dialog.get_ok_button().pressed.emit()
	_check(house.residents.size() == 1, "Apply autocomplete through the dialog")
	if house.residents.size() != 1: return
	var first: ResidentSpec = house.residents[0]
	_check(first.display_name == "Mio" and first.resident_id == "mio_2", "Keep custom display names")
	var packed := _repack(town, "BuilderTestPrefab")
	_check(packed.residents.size() == 1 and packed.residents[0].resident_id == "mio_2", "Repack accepted profile")
	history.undo()
	_check(house.residents.is_empty(), "Undo autocomplete in one step")
	history.redo()
	_check(house.residents[0] == first, "Redo restores exactly the previewed resident")
	var partial := ResidentSpec.new()
	partial.display_name = "Mio"
	partial.hunger = 88
	partial.appearance = 4
	partial.interest = "shore"
	house.residents.append(partial)
	tool._open(house)
	_check(tool._slots.selected == 1 and tool._shown.resident_id == "mio_3" and tool._shown.bed_id == "futon", "Prefer incomplete residents and avoid occupied IDs and beds")
	tool._another()
	tool._apply()
	var completed: ResidentSpec = house.residents[1]
	_check(completed.hunger == 88 and completed.interest == "shore" and completed.appearance == 4 and completed.thirst == partial.thirst, "Respect even default-valued authored choices")
	_check(house.residents[0] == first and partial.resident_id.is_empty() and not house.household_report({}).blockers.size(), "Only change the chosen slot and export a valid household")
	tool._open(house)
	_check(dialog.get_ok_button().disabled and "No free bed" in tool._preview.text, "No moving in without a free bed")
	tool._slots.select(1)
	tool._slots.item_selected.emit(1)
	tool._vary.hunger.button_pressed = true
	_check(tool._shown.hunger != 88 and tool._shown.interest == "shore" and tool._shown.resident_id == completed.resident_id, "Explicitly reroll only one detail")
	dialog.hide()
	history.undo()
	_check(house.residents[1] == partial and partial.bed_id.is_empty(), "Undo restores the incomplete spec")


func _gui_click(point: Vector2) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = point
	motion.global_position = point
	get_tree().root.push_input(motion, true)
	for i in 2: await get_tree().process_frame
	for down in [true, false]:
		var click := InputEventMouseButton.new()
		click.button_index = MOUSE_BUTTON_LEFT
		click.position = point
		click.global_position = point
		click.pressed = down
		get_tree().root.push_input(click, true)
		for i in 3: await get_tree().process_frame


func _repack(town: Node2D, node_path: NodePath) -> Node2D:
	var scene := PackedScene.new()
	var error := scene.pack(town)
	_check(error == OK, "Pack the edited scene")
	var copy := scene.instantiate(PackedScene.GEN_EDIT_STATE_MAIN)
	var item := copy.get_node_or_null(node_path) as Node2D
	var result := item.duplicate() as Node2D if item != null else null
	if result != null:
		result.queue_free()
	copy.free()
	return result


func _forward_click(plugin: EditorPlugin, point: Vector2) -> void:
	_forward_button(plugin, point, MOUSE_BUTTON_LEFT, true)
	_forward_button(plugin, point, MOUSE_BUTTON_LEFT, false)


func _forward_button(plugin: EditorPlugin, point: Vector2, button: MouseButton, pressed: bool, shift := false) -> void:
	var event := InputEventMouseButton.new()
	event.position = plugin._canvas_transform() * point
	event.button_index = button
	event.pressed = pressed
	event.shift_pressed = shift
	plugin._forward_canvas_gui_input(event)


func _find_builder(node: Node) -> EditorPlugin:
	if node is EditorPlugin and node.get_script() != null and node.get_script().resource_path == PLUGIN_SCRIPT:
		return node
	for child in node.get_children():
		var result := _find_builder(child)
		if result != null:
			return result
	return null


func _check(ok: bool, message: String) -> void:
	if not ok:
		_failed = true
		push_error(message)
