extends SceneTree
## Standalone headless checks for the reusable destination authoring scene. Run:
## godot --headless --path src/Game --script tests/Game.IntegrationTests/destinations.gd
const DESTINATION_SCENE := "res://world/destination.tscn"
const DESTINATION_SCRIPT := "res://world/destination.gd"
var failed := false

class FakeTown extends Node2D:
	var map_size := Vector2i(44, 28)
	var measured: Dictionary = {}
	func _measure() -> Dictionary:
		return measured

class FakeCottage extends Node2D:
	var room_id := ""
	var purpose := "residential"
	func site() -> Dictionary:
		var result := {"roomId": room_id, "origin": {"x": 0, "y": 0}}
		if purpose != "residential":
			result["purpose"] = purpose
		return result
	func room() -> Dictionary:
		return {"id": room_id, "width": 8, "height": 6, "objects": []}

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func make_town(measured: Dictionary = {}) -> FakeTown:
	var town := FakeTown.new()
	town.name = "Town"
	if not measured.is_empty():
		town.measured = measured
	root.add_child(town)
	return town

func new_destination(town: Node, node_name := "Destination") -> Node2D:
	var destination := (load(DESTINATION_SCENE) as PackedScene).instantiate() as Node2D
	destination.name = node_name
	town.add_child(destination)
	return destination

func place(destination: Node2D, cell: Vector2i) -> void:
	destination.set("position", Vector2(cell) * 32.0)

## Configures a valid, warning-free destination and returns it.
func placed(town: Node, node_name: String, cell: Vector2i, area := Vector2i(3, 2)) -> Node2D:
	var destination := new_destination(town, node_name)
	destination.area_size = area
	destination.arrival_offsets = [Vector2i(0, 0)] as Array[Vector2i]
	place(destination, cell)
	return destination

func joined(warnings: PackedStringArray) -> String:
	return "\n".join(warnings)

func has_warning(warnings: PackedStringArray, fragment: String) -> bool:
	for warning in warnings:
		if warning.contains(fragment):
			return true
	return false

func discard(node: Node) -> void:
	if node != null and is_instance_valid(node):
		if node.get_parent() != null:
			node.get_parent().remove_child(node)
		node.free()

func test_defaults_scene_and_inspector() -> void:
	var town := make_town()
	var destination := new_destination(town, "TideGarden")
	check(destination.get_script() == load(DESTINATION_SCRIPT), "Scene uses world/destination.gd")
	check(destination.destination_id == "" and destination.display_name == "", "IDs and names start empty (auto from the node name)")
	check(destination.kind == 0 and destination.kind_name() == "garden", "Default kind is garden")
	check(destination.area_size == Vector2i(4, 3), "Default area is 4 x 3 cells, got %s" % destination.area_size)
	check(destination.arrival_offsets == ([Vector2i(1, 1)] as Array[Vector2i]), "Default arrival offset is (1, 1)")
	check(destination.is_public and destination.familiar, "Default is public and familiar")
	check(Array(destination.activities) == ["rest", "walk"], "Default activities are rest and walk, got %s" % [destination.activities])
	check(destination.editor_warnings().is_empty(), "A default destination under Town has no warnings: %s" % joined(destination.editor_warnings()))

	# Inspector exposure and hints.
	var properties := {}
	for property in destination.get_property_list():
		properties[String(property.name)] = property
	for field in ["destination_id", "display_name", "kind", "area_size", "arrival_offsets", "is_public", "familiar", "activities"]:
		check(properties.has(field) and (int(properties[field].usage) & PROPERTY_USAGE_EDITOR) != 0, "Inspector exposes %s" % field)
	check(String(properties["kind"].hint_string) == "garden,shore,park,woodland,viewpoint,public,supermarket,church,restaurant,bar,other", "kind is an enum, got '%s'" % properties["kind"].hint_string)
	check(String(properties["activities"].hint_string).contains("rest,read,watch,walk,sit"), "activities offer the five allowed values, got '%s'" % properties["activities"].hint_string)
	check(int(properties["arrival_offsets"].type) == TYPE_ARRAY and String(properties["arrival_offsets"].hint_string).begins_with("6:"), "arrival_offsets is typed Array[Vector2i], got hint '%s'" % properties["arrival_offsets"].hint_string)

	# Default snapshot export.
	var listed: Array = load(DESTINATION_SCRIPT).entries(town, Vector2i.ZERO)
	check(listed.size() == 1, "Default destination exports one entry")
	if listed.size() == 1:
		check(listed[0] == {
			"id": "tide_garden", "name": "tide garden", "kind": "garden",
			"arrivals": [{"x": 1, "y": 1}], "activities": ["rest", "walk"],
			"public": true, "familiar": true,
		}, "Default entry is rebased and complete, got %s" % [listed[0]])

	# Explicit fields override the auto values.
	destination.destination_id = "  tide_pool  "
	destination.display_name = "  Tide Pool  "
	check(destination.resolved_id() == "tide_pool", "Explicit Destination ID is trimmed")
	check(destination.resolved_name() == "Tide Pool", "Explicit Display Name is trimmed")
	destination.display_name = ""
	check(destination.resolved_name() == "tide pool", "Empty Display Name falls back to the ID with spaces")
	destination.display_name = "Tide Pool"
	destination.kind = 1
	destination.is_public = false
	destination.familiar = false
	listed = load(DESTINATION_SCRIPT).entries(town, Vector2i.ZERO)
	check(listed[0]["id"] == "tide_pool" and listed[0]["name"] == "Tide Pool" and listed[0]["kind"] == "shore", "Kind and names round-trip, got %s" % [listed[0]])
	check(listed[0]["public"] == false and listed[0]["familiar"] == false, "Public and familiar flags round-trip")

	# Setter clamps keep the stored data inside the contract.
	destination.area_size = Vector2i(0, -3)
	check(destination.area_size == Vector2i(1, 1), "Area Size clamps to at least 1 x 1, got %s" % destination.area_size)
	destination.area_size = Vector2i(900, 5)
	check(destination.area_size == Vector2i(512, 5), "Area Size clamps to at most 512, got %s" % destination.area_size)
	destination.kind = 99
	check(destination.kind_name() == "other", "Unknown kind index clamps to the last enum value")
	destination.kind = -4
	check(destination.kind_name() == "garden", "Negative kind index clamps to garden")

	# Auto IDs are snake_case and duplicated node names become distinct.
	destination.area_size = Vector2i(4, 3)
	destination.arrival_offsets = [Vector2i(1, 1)] as Array[Vector2i]
	destination.kind = 0
	var copy := new_destination(town, "TideGarden2")
	check(copy.resolved_id() == "tide_garden_2", "A numbered duplicate name slugs with an underscore, got %s" % copy.resolved_id())
	discard(town)

func test_snapping_and_negative_cells() -> void:
	var town := make_town({"ok": true, "origin": Vector2i(-5, -2), "size": Vector2i(24, 18)})
	var destination := new_destination(town, "Snapped")
	destination.area_size = Vector2i(2, 2)
	destination.arrival_offsets = [Vector2i(0, 0)] as Array[Vector2i]
	destination.set("position", Vector2(45, 70))
	check(destination.position == Vector2(32, 64), "Outside position writes snap to the nearest cell, got %s" % destination.position)
	check(destination.origin_cell() == Vector2i(1, 2), "origin_cell reports editor cells, got %s" % destination.origin_cell())
	destination.set("position", Vector2(50, 47))
	check(destination.position == Vector2(64, 32), "Snapping rounds up past the half cell, got %s" % destination.position)
	destination.set("position", Vector2(-45, -70))
	check(destination.position == Vector2(-32, -64), "Negative positions snap to negative cells, got %s" % destination.position)
	check(destination.origin_cell() == Vector2i(-1, -2), "Negative cell is (-1, -2), got %s" % destination.origin_cell())
	destination.set("position", Vector2(-50, -16))
	check(destination.position == Vector2(-64, -32), "Negative half cells round away from zero, got %s" % destination.position)
	check(destination.origin_cell() == Vector2i(-2, -1), "Half-cell negative snaps to (-2, -1), got %s" % destination.origin_cell())

	# A destination on negative editor cells rebases correctly against a negative origin.
	place(destination, Vector2i(-3, 0))
	destination.area_size = Vector2i(4, 3)
	destination.arrival_offsets = [Vector2i(0, 0), Vector2i(2, 1)] as Array[Vector2i]
	var listed: Array = load(DESTINATION_SCRIPT).entries(town, Vector2i(-5, -2))
	check(listed.size() == 1, "Destination at negative cells is exported")
	if listed.size() == 1:
		check(listed[0]["arrivals"] == [{"x": 2, "y": 2}, {"x": 4, "y": 3}], "Negative cells rebase against a negative origin, got %s" % [listed[0]["arrivals"]])
	check(destination.editor_warnings().is_empty(), "Negative-origin destination inside painted bounds is clean: %s" % joined(destination.editor_warnings()))
	# With origin zero the raw negative editor cells are rejected as off-grid.
	listed = load(DESTINATION_SCRIPT).entries(town, Vector2i.ZERO)
	check(listed.is_empty(), "Rebased negative arrivals leave nothing to export, got %s" % [listed])
	# Choosing the painted origin again restores the destination.
	listed = load(DESTINATION_SCRIPT).entries(town, Vector2i(-5, -2))
	check(listed.size() == 1, "Destination returns with its painted origin")
	discard(town)

func test_entries_collect_and_rebase() -> void:
	var town := make_town({"ok": true, "origin": Vector2i(-5, -2), "size": Vector2i(24, 18)})
	var plain := Node2D.new()
	plain.name = "Ground"
	town.add_child(plain)
	var decor := Node2D.new()
	decor.name = "Decor"
	town.add_child(decor)
	var nested := new_destination(decor, "Nested")
	nested.area_size = Vector2i(2, 2)
	nested.arrival_offsets = [Vector2i(0, 0)] as Array[Vector2i]

	var garden := new_destination(town, "TideGarden")
	place(garden, Vector2i(-3, 0))
	garden.area_size = Vector2i(4, 3)
	garden.arrival_offsets = [Vector2i(0, 0), Vector2i(2, 1)] as Array[Vector2i]
	garden.activities = PackedStringArray(["watch", "sit"])

	var view := new_destination(town, "HarbourView")
	view.destination_id = "  harbour_view  "
	view.display_name = "Harbour View"
	place(view, Vector2i(4, 8))
	view.area_size = Vector2i(3, 2)
	view.kind = 4
	view.arrival_offsets = [Vector2i(1, 1)] as Array[Vector2i]
	view.activities = PackedStringArray(["rest", "read", "watch", "walk", "sit"])
	view.is_public = false
	view.familiar = false

	var script := load(DESTINATION_SCRIPT)
	var listed: Array = script.entries(town, Vector2i(-5, -2))
	check(listed.size() == 2, "Only direct destination children are collected, got %d entries" % listed.size())
	if listed.size() == 2:
		check(listed[0] == {
			"id": "tide_garden", "name": "tide garden", "kind": "garden",
			"arrivals": [{"x": 2, "y": 2}, {"x": 4, "y": 3}],
			"activities": ["watch", "sit"], "public": true, "familiar": true,
		}, "First entry is rebased and trimmed, got %s" % [listed[0]])
		check(listed[1] == {
			"id": "harbour_view", "name": "Harbour View", "kind": "viewpoint",
			"arrivals": [{"x": 10, "y": 11}],
			"activities": ["rest", "read", "watch", "walk", "sit"], "public": false, "familiar": false,
		}, "Second entry is rebased and keeps tree order, got %s" % [listed[1]])
		for entry in listed:
			for key in entry:
				check(key in ["id", "name", "kind", "arrivals", "activities", "public", "familiar"], "Unexpected entry key %s" % key)
			check(entry["arrivals"].size() > 0 and entry["activities"].size() > 0, "Entry has arrivals and activities")
			check(typeof(entry["public"]) == TYPE_BOOL and typeof(entry["familiar"]) == TYPE_BOOL, "Flags are bools")
			for arrival in entry["arrivals"]:
				check(typeof(arrival["x"]) == TYPE_INT and typeof(arrival["y"]) == TYPE_INT and arrival.x >= 0 and arrival.y >= 0, "Arrival is an in-grid {x, y} int point, got %s" % [arrival])
			for activity in entry["activities"]:
				check(typeof(activity) == TYPE_STRING, "Activities are strings")
	check(nested.editor_warnings().size() > 0 and joined(nested.editor_warnings()).contains("nested inside 'Decor'"), "A nested destination explains why it is ignored: %s" % joined(nested.editor_warnings()))
	check(garden.editor_warnings().is_empty(), "Garden is warning-free: %s" % joined(garden.editor_warnings()))
	check(view.editor_warnings().is_empty(), "Viewpoint is warning-free: %s" % joined(view.editor_warnings()))

	# A different origin shifts every exported arrival by the same delta.
	listed = script.entries(town, Vector2i(-6, -3))
	check(listed.size() == 2 and listed[0]["arrivals"] == [{"x": 3, "y": 3}, {"x": 5, "y": 4}] and listed[1]["arrivals"] == [{"x": 11, "y": 12}], "Another origin shifts arrivals, got %s" % [listed[0]["arrivals"] if listed.size() > 0 else "none"])
	# An origin that pushes an arrival onto a negative snapshot cell drops that arrival.
	listed = script.entries(town, Vector2i.ZERO)
	check(listed.size() == 1 and listed[0]["id"] == "harbour_view" and listed[0]["arrivals"] == [{"x": 5, "y": 9}], "Arrivals rebased onto negative cells are ignored, got %s" % [listed])
	check(script.entries(null, Vector2i.ZERO).is_empty(), "entries(null) is empty")
	var empty_town := make_town()
	check(script.entries(empty_town, Vector2i.ZERO).is_empty(), "A town without destinations exports nothing")
	var bare := Node.new()
	check(script.entries(bare, Vector2i.ZERO).is_empty(), "A non-town node without children exports nothing")
	bare.free()
	discard(town)
	discard(empty_town)

func test_filtering_and_left_out() -> void:
	var town := make_town()
	var script := load(DESTINATION_SCRIPT)

	var messy := placed(town, "Messy", Vector2i(2, 2), Vector2i(4, 3))
	messy.arrival_offsets = [Vector2i(0, 0), Vector2i(9, 0), Vector2i(1, 1), Vector2i(1, 1), Vector2i(-1, 0), Vector2i(3, 2)] as Array[Vector2i]
	messy.activities = PackedStringArray(["sit", "dance", "sit", " rest ", "watch"])

	var edge := placed(town, "Edge", Vector2i(42, 26), Vector2i(4, 3))
	edge.arrival_offsets = [Vector2i(0, 0), Vector2i(3, 0)] as Array[Vector2i]

	var many := placed(town, "Many", Vector2i(0, 8), Vector2i(8, 8))
	var many_offsets: Array[Vector2i] = []
	for index in 40:
		many_offsets.append(Vector2i(index % 8, index / 8))
	many.arrival_offsets = many_offsets

	var no_arrivals := placed(town, "NoArrivals", Vector2i(10, 2), Vector2i(2, 2))
	no_arrivals.arrival_offsets = [] as Array[Vector2i]

	var bad_arrivals := placed(town, "BadArrivals", Vector2i(10, 5), Vector2i(2, 2))
	bad_arrivals.arrival_offsets = [Vector2i(5, 5)] as Array[Vector2i]

	var no_fun := placed(town, "NoFun", Vector2i(10, 8), Vector2i(2, 2))
	no_fun.activities = PackedStringArray(["dance", "swim"])

	var nameless := placed(town, "!!!", Vector2i(10, 11), Vector2i(2, 2))
	check(nameless.resolved_id() == "", "A name with no letters or digits cannot make an ID")

	var first := placed(town, "First", Vector2i(14, 2), Vector2i(2, 2))
	first.destination_id = "spring"
	var second := placed(town, "Second", Vector2i(14, 5), Vector2i(2, 2))
	second.destination_id = "spring"

	var listed: Array = script.entries(town, Vector2i.ZERO)
	var ids := []
	for entry in listed:
		ids.append(entry["id"])
	check(ids == ["messy", "edge", "many", "spring"], "Only valid, uniquely owned IDs are exported, got %s" % [ids])
	var by_id := {}
	for entry in listed:
		by_id[entry["id"]] = entry

	# Unknown, duplicate and padded activities.
	if by_id.has("messy"):
		check(by_id["messy"]["activities"] == ["sit", "rest", "watch"], "Allowed activities are kept once in order, got %s" % [by_id["messy"]["activities"]])
		check(by_id["messy"]["arrivals"] == [{"x": 2, "y": 2}, {"x": 3, "y": 3}, {"x": 5, "y": 4}], "In-area arrivals are kept once and stay in area order, got %s" % [by_id["messy"]["arrivals"]])
	var messy_warnings: PackedStringArray = messy.editor_warnings()
	check(has_warning(messy_warnings, "Activity 'dance' is not one of rest, read, watch, walk or sit"), "Unknown activity is reported")
	check(has_warning(messy_warnings, "Activity 'sit' is listed more than once"), "Duplicate activity is reported")
	check(has_warning(messy_warnings, "Arrival offset (9, 0) is outside the 4 x 3 area"), "Out-of-area arrival is reported")
	check(has_warning(messy_warnings, "Arrival offset (-1, 0) is outside the 4 x 3 area"), "Negative arrival offset is reported")
	check(has_warning(messy_warnings, "Arrival offset (1, 1) is listed more than once"), "Duplicate arrival is reported")
	check(messy.resolved_id() == "messy", "Sanitized destination itself stays valid")

	# Arrival beyond Map Size (44 x 28).
	if by_id.has("edge"):
		check(by_id["edge"]["arrivals"] == [{"x": 42, "y": 26}], "Arrival outside Map Size is ignored, got %s" % [by_id["edge"]["arrivals"]])
	check(has_warning(edge.editor_warnings(), "Arrival at cell (45, 26) is outside Town's Map Size (44, 28)"), "Off-map arrival is reported: %s" % joined(edge.editor_warnings()))

	# At most 32 arrivals.
	if by_id.has("many"):
		check(by_id["many"]["arrivals"].size() == 32, "At most 32 arrivals are exported, got %d" % by_id["many"]["arrivals"].size())
		check(by_id["many"]["arrivals"][31] == {"x": 7, "y": 11}, "The first 32 offsets win, got %s" % [by_id["many"]["arrivals"][31]])
	check(has_warning(many.editor_warnings(), "allow at most 32 arrival offsets"), "Too many arrivals are reported")
	check(not has_warning(many.editor_warnings(), "No usable arrival point"), "A capped destination is still exported")

	# Destinations left out entirely.
	check(not by_id.has("no_arrivals") and not by_id.has("bad_arrivals") and not by_id.has("no_fun"), "Invalid destinations are left out")
	check(has_warning(no_arrivals.editor_warnings(), "Add at least one arrival offset"), "Empty arrivals are reported: %s" % joined(no_arrivals.editor_warnings()))
	check(has_warning(bad_arrivals.editor_warnings(), "No usable arrival point remains"), "All-invalid arrivals are reported: %s" % joined(bad_arrivals.editor_warnings()))
	var fun_warnings: PackedStringArray = no_fun.editor_warnings()
	check(has_warning(fun_warnings, "Add at least one activity from rest, read, watch, walk or sit"), "Empty activities are reported: %s" % joined(fun_warnings))
	check(has_warning(fun_warnings, "Activity 'dance'") and has_warning(fun_warnings, "Activity 'swim'"), "Each rejected activity is named")
	check(has_warning(nameless.editor_warnings(), "Set Destination ID"), "An un-sluggable node name is reported: %s" % joined(nameless.editor_warnings()))

	# Duplicate IDs: the first node keeps the ID, the later one is left out and warned.
	check(not has_warning(first.editor_warnings(), "also used by earlier sibling"), "The first owner of an ID has no duplicate warning")
	check(has_warning(second.editor_warnings(), "Destination ID 'spring' is also used by earlier sibling destination 'First'"), "The later duplicate is reported: %s" % joined(second.editor_warnings()))

	# Fixing the broken destinations brings them back without touching the rest.
	no_arrivals.arrival_offsets = [Vector2i(1, 0)] as Array[Vector2i]
	bad_arrivals.arrival_offsets = [Vector2i(1, 1)] as Array[Vector2i]
	no_fun.activities = PackedStringArray(["sit"])
	nameless.destination_id = "little_spot"
	second.destination_id = "spring_too"
	listed = script.entries(town, Vector2i.ZERO)
	ids = []
	for entry in listed:
		ids.append(entry["id"])
	check(ids == ["messy", "edge", "many", "no_arrivals", "bad_arrivals", "no_fun", "little_spot", "spring", "spring_too"], "Fixed destinations join in tree order, got %s" % [ids])
	check(no_arrivals.editor_warnings().is_empty() and bad_arrivals.editor_warnings().is_empty() and no_fun.editor_warnings().is_empty() and nameless.editor_warnings().is_empty() and second.editor_warnings().is_empty(), "Fixed destinations are warning-free")
	discard(town)

func test_public_building_ids() -> void:
	var town := make_town({"ok": true, "origin": Vector2i.ZERO, "size": Vector2i(20, 20)})
	var hall_destination := placed(town, "CommunityHall", Vector2i(2, 2))
	hall_destination.arrival_offsets = [Vector2i(1, 0)] as Array[Vector2i]
	var baker_destination := placed(town, "BakerHouse", Vector2i(6, 2))
	baker_destination.arrival_offsets = [Vector2i(1, 0)] as Array[Vector2i]
	var hall := FakeCottage.new()
	hall.name = "Hall"
	hall.room_id = "community_hall"
	hall.purpose = "public"
	town.add_child(hall)
	var home := FakeCottage.new()
	home.name = "Home"
	home.room_id = "baker_house"
	home.purpose = "residential"
	town.add_child(home)
	var listed: Array = load(DESTINATION_SCRIPT).entries(town, Vector2i.ZERO)
	check(listed.is_empty(), "Public destinations cannot claim a building's ID or its private seats")
	check(has_warning(hall_destination.editor_warnings(), "Destination ID 'community_hall' is already used by building 'Hall'"), "Public building collision is reported: %s" % joined(hall_destination.editor_warnings()))
	check(has_warning(baker_destination.editor_warnings(), "already used by building"), "A private home reserves its own room ID")
	discard(town)

func test_editor_warnings() -> void:
	var script := load(DESTINATION_SCRIPT)
	# A detached destination explains that it needs a parent.
	var loose := (load(DESTINATION_SCENE) as PackedScene).instantiate() as Node2D
	check(has_warning(loose.editor_warnings(), "Place this Destination directly under Town"), "A parentless destination is reported: %s" % joined(loose.editor_warnings()))
	check(loose._get_configuration_warnings().is_empty(), "Configuration warnings are silent outside the editor")
	loose.free()

	var town := make_town()
	var garden := placed(town, "Garden", Vector2i(1, 1), Vector2i(4, 3))
	garden.arrival_offsets = [Vector2i(1, 1)] as Array[Vector2i]
	check(garden.editor_warnings().is_empty(), "Valid destination has no warnings: %s" % joined(garden.editor_warnings()))

	# Map Size checks for the area and for arrivals.
	var corner := placed(town, "Corner", Vector2i(42, 26), Vector2i(4, 3))
	corner.arrival_offsets = [Vector2i(0, 0), Vector2i(3, 0)] as Array[Vector2i]
	var corner_warnings: PackedStringArray = corner.editor_warnings()
	check(has_warning(corner_warnings, "The 4 x 3 destination area at cell (42, 26) extends outside Town's Map Size (44, 28)"), "Area outside Map Size is reported: %s" % joined(corner_warnings))
	check(has_warning(corner_warnings, "Arrival at cell (45, 26) is outside Town's Map Size (44, 28)"), "Arrival outside Map Size is reported: %s" % joined(corner_warnings))
	check(has_warning(corner_warnings, "No usable arrival point remains") == false, "One valid arrival remains")

	# Nested under a Town container.
	var container := Node2D.new()
	container.name = "Container"
	town.add_child(container)
	var nested := new_destination(container, "Nested")
	place(nested, Vector2i(1, 1))
	check(has_warning(nested.editor_warnings(), "This destination is nested inside 'Container'"), "Nested destination is reported: %s" % joined(nested.editor_warnings()))
	container.remove_child(nested)
	town.add_child(nested)
	nested.name = "Unnested"
	check(nested.editor_warnings().is_empty(), "Promoting the destination to Town clears the nesting warning: %s" % joined(nested.editor_warnings()))
	discard(town)

	# Painted bounds with a negative origin take priority over Map Size.
	var painted := make_town({"ok": true, "origin": Vector2i(-4, -3), "size": Vector2i(10, 8)})
	var inside := placed(painted, "Inside", Vector2i(-4, -3), Vector2i(4, 3))
	inside.arrival_offsets = [Vector2i(0, 0), Vector2i(3, 2)] as Array[Vector2i]
	check(inside.editor_warnings().is_empty(), "Painted-bounds destination is clean: %s" % joined(inside.editor_warnings()))
	check(script.entries(painted, Vector2i(-4, -3)).size() == 1, "Painted-bounds destination exports")

	var spill := placed(painted, "Spill", Vector2i(5, 4), Vector2i(3, 2))
	spill.arrival_offsets = [Vector2i(0, 0), Vector2i(1, 1)] as Array[Vector2i]
	var spill_warnings: PackedStringArray = spill.editor_warnings()
	check(has_warning(spill_warnings, "The 3 x 2 destination area at cell (5, 4) extends outside Town's painted bounds"), "Area outside painted bounds is reported: %s" % joined(spill_warnings))
	check(has_warning(spill_warnings, "Arrival at cell (6, 5) is outside Town's painted bounds"), "Arrival outside painted bounds is reported: %s" % joined(spill_warnings))
	check(not has_warning(spill_warnings, "Map Size"), "Painted bounds are named instead of Map Size")
	var spill_listed: Array = script.entries(painted, Vector2i(-4, -3))
	check(spill_listed.size() == 2 and spill_listed[1]["arrivals"] == [{"x": 9, "y": 7}], "Only the on-ground arrival is exported, got %s" % [spill_listed[1]["arrivals"] if spill_listed.size() > 1 else "none"])

	# Fixing position and area clears every warning.
	spill.area_size = Vector2i(1, 1)
	spill.arrival_offsets = [Vector2i(0, 0)] as Array[Vector2i]
	place(spill, Vector2i(0, 0))
	check(spill.editor_warnings().is_empty(), "Fixing the spill clears warnings: %s" % joined(spill.editor_warnings()))
	discard(painted)

func test_runtime_silence() -> void:
	var town := make_town()
	var destination := (load(DESTINATION_SCENE) as PackedScene).instantiate() as Node2D
	destination.name = "!!!!"
	destination.z_index = 4090
	destination.activities = PackedStringArray(["dance"])
	destination.arrival_offsets = [Vector2i(99, 99)] as Array[Vector2i]
	town.add_child(destination)
	await process_frame
	await process_frame
	check(not destination.is_processing(), "Runtime destination does not poll for editor changes")
	check(destination.z_index == 0, "Runtime resets the saved editor overlay depth, got %d" % destination.z_index)
	check(destination.get_child_count() == 0, "Runtime destination creates no overlay children")
	# Calling the draw override outside the editor must return before any draw
	# command; otherwise Godot logs 'Drawing is only allowed inside NOTIFICATION_DRAW'.
	destination._draw()
	check(destination._get_configuration_warnings().is_empty(), "Broken destination still reports no configuration warnings at runtime: %s" % joined(destination._get_configuration_warnings()))
	check(destination.editor_warnings().size() > 0, "The same problems are reported when asked explicitly")
	var listed: Array = load(DESTINATION_SCRIPT).entries(town, Vector2i.ZERO)
	check(listed.is_empty(), "Broken destination is left out at runtime too")

	# Setters are harmless at runtime and the data contract still works.
	destination.activities = PackedStringArray(["sit"])
	destination.arrival_offsets = [Vector2i(0, 0)] as Array[Vector2i]
	destination.destination_id = "little_spot"
	destination.name = "LittleSpot"
	listed = load(DESTINATION_SCRIPT).entries(town, Vector2i.ZERO)
	check(listed.size() == 1 and listed[0]["id"] == "little_spot" and listed[0]["activities"] == ["sit"], "Runtime edits update the snapshot entry, got %s" % [listed])
	check(destination._get_configuration_warnings().is_empty(), "Configuration warnings stay silent at runtime")
	check(destination.z_index == 0 and not destination.is_processing(), "Nothing restores editor state at runtime")
	discard(town)

func run() -> void:
	await test_runtime_silence()
	test_defaults_scene_and_inspector()
	test_snapping_and_negative_cells()
	test_entries_collect_and_rebase()
	test_filtering_and_left_out()
	test_public_building_ids()
	test_editor_warnings()
	if not failed:
		print("Engawa destinations passed")
	quit(1 if failed else 0)
