extends SceneTree
## Headless checks for the reusable cottage authoring scene. Run in a temp copy:
## godot --headless --path src/Game --script tests/Game.IntegrationTests/cottages.gd
const COTTAGE_SCENE := "res://world/cottage.tscn"
const COTTAGE_SCRIPT := "res://world/cottage.gd"
const FUTON_PATH := "res://assets/original/seaside/futon.png"
const BED_PATH := "res://assets/original/seaside/bed.png"
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func make_town() -> Node2D:
	var town := Node2D.new()
	town.name = "Town"
	root.add_child(town)
	return town

func discard(node: Node) -> void:
	if node != null and is_instance_valid(node):
		if node.get_parent() != null:
			node.get_parent().remove_child(node)
		node.free()

func new_cottage(town: Node, node_name := "Cottage") -> Node2D:
	var cottage := (load(COTTAGE_SCENE) as PackedScene).instantiate() as Node2D
	cottage.name = node_name
	town.add_child(cottage)
	return cottage

func ids(room: Dictionary) -> Array:
	var out := []
	for obj in room["objects"]:
		out.append(obj["id"])
	return out

func object_by_id(room: Dictionary, id: String) -> Dictionary:
	for obj in room["objects"]:
		if obj["id"] == id:
			return obj
	return {}

func nowarn_room(room: Dictionary) -> bool:
	return room.has("id") and room.has("width") and room.has("height") and room.has("objects")

func normalized_objects(objects: Array) -> Array:
	var out := []
	for raw in objects:
		var obj: Dictionary = raw
		out.append({
			"id": String(obj["id"]),
			"position": {"x": int(obj["position"]["x"]), "y": int(obj["position"]["y"])},
			"interactionPoint": {"x": int(obj["interactionPoint"]["x"]), "y": int(obj["interactionPoint"]["y"])},
			"width": int(obj.get("width", 1)),
			"height": int(obj.get("height", 1)),
		})
	return out

func check_room_valid(room: Dictionary, label: String) -> void:
	check(nowarn_room(room), "%s: room has the contract keys" % label)
	var width := int(room.get("width", 0))
	var height := int(room.get("height", 0))
	check(width == 8 and height == 6, "%s: room stays 8 x 6" % label)
	check(not String(room.get("id", "")).is_empty(), "%s: room id is non-empty" % label)
	var seen_ids := {}
	var seen_ports := {}
	var footprints: Array = []
	for raw in room.get("objects", []):
		var obj: Dictionary = raw
		var id := String(obj.get("id", ""))
		var cell := Vector2i(int(obj["position"]["x"]), int(obj["position"]["y"]))
		var port := Vector2i(int(obj["interactionPoint"]["x"]), int(obj["interactionPoint"]["y"]))
		var w := int(obj.get("width", 0))
		var h := int(obj.get("height", 0))
		check(not id.is_empty() and not seen_ids.has(id), "%s: unique object id '%s'" % [label, id])
		seen_ids[id] = true
		check(w > 0 and h > 0, "%s/%s: positive footprint" % [label, id])
		check(cell.x >= 0 and cell.y >= 0 and cell.x + w <= width and cell.y + h <= height, "%s/%s: footprint inside room" % [label, id])
		check(port.x >= 0 and port.y >= 0 and port.x < width and port.y < height, "%s/%s: interaction point inside room" % [label, id])
		check(not seen_ports.has(port), "%s/%s: interaction point is not reused" % [label, id])
		seen_ports[port] = true
		for previous in footprints:
			var other_cell: Vector2i = previous["cell"]
			var other_w: int = previous["width"]
			var other_h: int = previous["height"]
			var overlap := cell.x < other_cell.x + other_w and cell.x + w > other_cell.x and cell.y < other_cell.y + other_h and cell.y + h > other_cell.y
			check(not overlap, "%s/%s: does not overlap %s" % [label, id, previous["id"]])
			check(not (port.x >= other_cell.x and port.x < other_cell.x + other_w and port.y >= other_cell.y and port.y < other_cell.y + other_h), "%s/%s: interaction point clears %s" % [label, id, previous["id"]])
			check(not (previous["port"].x >= cell.x and previous["port"].x < cell.x + w and previous["port"].y >= cell.y and previous["port"].y < cell.y + h), "%s/%s: does not cover %s's interaction point" % [label, id, previous["id"]])
		check(not (port.x >= cell.x and port.x < cell.x + w and port.y >= cell.y and port.y < cell.y + h), "%s/%s: interaction point is outside its own footprint" % [label, id])
		footprints.append({"id": id, "cell": cell, "width": w, "height": h, "port": port})

func test_site_facade_snapping() -> void:
	var town := make_town()
	var cottage := new_cottage(town, "SeasideGuest")
	check(cottage.site() == {"roomId": "seaside_guest", "origin": {"x": 0, "y": 0}}, "Auto room ID is snake_case from the node name")
	cottage.set("position", Vector2(45, 70))
	check(cottage.position == Vector2(32, 64), "External position writes snap to 32 px cells, got %s" % cottage.position)
	cottage.set("position", Vector2(500, 200))
	check(cottage.position == Vector2(512, 192), "Snapping uses the nearest cell, got %s" % cottage.position)
	check(cottage.site() == {"roomId": "seaside_guest", "origin": {"x": 16, "y": 6}}, "site() reports editor cells at the top-left tile")
	check(cottage.facade() == "cottage", "Blue roof uses the cottage facade")
	cottage.set("roof", 1)
	check(cottage.facade() == "neighbour", "Red roof uses the neighbour facade")
	cottage.set("roof", 0)
	check(cottage.facade() == "cottage", "Roof choice round-trips")
	cottage.set("room_id", "  custom_room  ")
	check(cottage.site()["roomId"] == "custom_room" and cottage.room()["id"] == "custom_room", "Explicit room ID overrides the node name")
	cottage.set("room_id", "")
	var second := new_cottage(town, "SeasideGuest2")
	check(second.site()["roomId"] == "seaside_guest_2", "Duplicated node names yield distinct stable room IDs")
	second.set("room_id", "custom_room")
	cottage.set("room_id", "custom_room")
	check(cottage.site()["roomId"] == "custom_room" and second.site()["roomId"] == "custom_room", "Explicit IDs stay explicit; duplicate siblings are reported by editor warnings")
	check(cottage.room()["width"] == 8 and cottage.room()["height"] == 6, "Empty cottage is a valid 8 x 6 room")
	check_room_valid(cottage.room(), "empty cottage")
	check(not cottage.is_processing(), "Runtime cottage does not run editor polling")
	discard(town)

func test_new_furniture_ids_footprints_ports() -> void:
	var town := make_town()
	var cottage := new_cottage(town, "FurnishedCottage")
	cottage.set("position", Vector2(3 * 32, 4 * 32))
	var bed := cottage.add_furniture("bed", Vector2i(0, 0)) as Node2D
	var table := cottage.add_furniture("table", Vector2i(3, 3)) as Node2D
	var table2 := cottage.add_furniture("table", Vector2i(3, 0)) as Node2D
	var sink := cottage.add_furniture("kitchen_sink", Vector2i(7, 0)) as Node2D
	var pot := cottage.add_furniture("pot", Vector2i(7, 5)) as Node2D
	var futon := cottage.add_furniture("futon", Vector2i(5, 3)) as Node2D
	check(bed != null and table != null and table2 != null and sink != null and pot != null and futon != null, "All five furniture kinds can be added")
	check(bed.name == &"bed" and table.name == &"table" and table2.name == &"table_2", "Add buttons create canonical names with numeric suffixes")
	check(sink.name == &"kitchen_sink" and pot.name == &"pot" and futon.name == &"futon", "Canonical template names for sink, pot and futon")
	check(is_equal_approx(bed.position.x, 32.0) and is_equal_approx(bed.position.y, 32.0), "Furniture local cell (0, 0) is at (32, 32) inside the shell")
	# Renaming a duplicated furniture node keeps the capability prefix rule.
	table2.name = "Table2"
	var room: Dictionary = cottage.room()
	check(ids(room) == ["bed", "table", "table_2", "kitchen_sink", "pot", "futon"], "Auto IDs follow node name plus suffix, got %s" % [ids(room)])
	check(cottage.room_warnings().is_empty(), "Laid-out new furniture has no warnings, got %s" % [cottage.room_warnings()])
	check_room_valid(room, "new furniture")
	var buried_bed := object_by_id(room, "bed")
	check(buried_bed["position"] == {"x": 0, "y": 0} and buried_bed["width"] == 2 and buried_bed["height"] == 3, "Bed footprint is automatic (2 x 3)")
	check(buried_bed["interactionPoint"] == {"x": 0, "y": 3}, "Automatic point prefers the front (below) cell, got %s" % [buried_bed["interactionPoint"]])
	var table_obj := object_by_id(room, "table")
	check(table_obj["width"] == 2 and table_obj["height"] == 2 and table_obj["interactionPoint"] == {"x": 3, "y": 5}, "Table is 2 x 2 with automatic front point, got %s" % [table_obj])
	var pot_obj := object_by_id(room, "pot")
	check(pot_obj["width"] == 1 and pot_obj["height"] == 1 and pot_obj["interactionPoint"] == {"x": 6, "y": 5}, "Bottom-right pot falls back to its free left cell, got %s" % [pot_obj])
	var futon_obj := object_by_id(room, "futon")
	check(futon_obj["width"] == 2 and futon_obj["height"] == 2 and futon_obj["interactionPoint"] == {"x": 5, "y": 5}, "Futon is 2 x 2; its point avoids the pot's used cell, got %s" % [futon_obj])
	# Custom relative offsets survive movement; -1, 0 is a valid custom offset.
	table.set("interaction_offset", Vector2i(-1, 0))
	check(object_by_id(cottage.room(), "table")["interactionPoint"] == {"x": 2, "y": 3}, "Custom offset (-1, 0) is accepted")
	table.set("interaction_offset", Vector2i(0, -3))
	check(object_by_id(cottage.room(), "table")["interactionPoint"] == {"x": 3, "y": 5}, "Cannot interact with a table across the room")
	table.set("interaction_offset", Vector2i(-1, 0))
	table.set("position", Vector2(1 * 32, 1 * 32)) # cell (0, 0), overlapping the earlier bed footprint
	room = cottage.room()
	check(object_by_id(room, "table").is_empty(), "Later furniture overlapping an earlier piece is omitted from room()")
	check(object_by_id(room, "futon").is_empty() == false, "The winning earlier furniture stays in room()")
	check(cottage.room_warnings().size() > 0, "Overlap produces an editor/test warning")
	# Move it to a valid lower-left cell, then test an out-of-room custom point fallback.
	table.set("position", Vector2(1 * 32, 5 * 32)) # cell (0, 4), footprint (0, 4)..(1, 5); custom port would be (-1, 4)
	room = cottage.room()
	table_obj = object_by_id(room, "table")
	check(not table_obj.is_empty(), "Moved table returns to room()")
	check(table_obj["position"] == {"x": 0, "y": 4}, "Snapped table cell follows its node position")
	check(table_obj["interactionPoint"]["x"] >= 0 and table_obj["interactionPoint"]["y"] >= 0, "Invalid custom point falls back inside the room")
	check(cottage.room_warnings().size() > 0, "Invalid custom point fallback is reported")
	check_room_valid(room, "moved furniture")
	# Explicit ID and duplicate resolution.
	var shelf_a: Node2D = cottage.add_furniture("pot", Vector2i(2, 5), "pot")
	var shelf_b: Node2D = cottage.add_furniture("pot", Vector2i(2, 0), "pot")
	check(shelf_a != null and shelf_b != null, "Explicit IDs can be supplied")
	room = cottage.room()
	check(ids(room).count("pot") == 1 and ids(room).count("pot_2") == 1, "Duplicate explicit IDs become unique deterministically, got %s" % [ids(room)])
	check(cottage.room_warnings().size() > 0, "Duplicate explicit ID is reported")
	check_room_valid(room, "duplicate ids")
	# A non-canonical node name falls back to a capability-safe auto ID.
	shelf_b.name = "SugarJar"
	room = cottage.room()
	check(ids(room).count("pot") >= 1 and ids(room).count("pot_2") >= 1, "Non-canonical item names still produce usable pot IDs, got %s" % [ids(room)])
	# Item positions snap through outside writes too.
	var before := pot.position
	pot.set("position", Vector2(260, 190))
	check(pot.position.x == 256.0 and pot.position.y == 192.0, "Furniture positions snap to 32 px cells, got %s" % pot.position)
	pot.set("position", before)
	check(object_by_id(cottage.room(), "pot")["interactionPoint"] == {"x": 6, "y": 5}, "Pot returns to its automatic side point after moving back")
	# Out-of-room items are omitted rather than corrupting the room.
	var outside := cottage.add_furniture("sink", Vector2i(8, 0)) as Node2D
	check(outside != null and outside.position == Vector2(9 * 32, 32), "Out-of-room placement is represented at its actual cell")
	room = cottage.room()
	check(not ids(room).has("kitchen_sink_2") and ids(room).has("kitchen_sink"), "Out-of-room sink is omitted while the valid sink stays")
	check(cottage.room_warnings().size() > 0, "Out-of-room furniture is reported")
	check_room_valid(room, "out of room")
	outside.set("position", Vector2(7 * 32, 2 * 32)) # cell (6, 1), footprint (6, 1)
	room = cottage.room()
	check(ids(room).has("kitchen_sink_2"), "Sink is included after moving in")
	check_room_valid(room, "all furniture")
	# Inspector role property visibility.
	var root_visible := {}
	for property in cottage.get_property_list():
		root_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	check(root_visible.get("roof", false) and root_visible.get("preview_interior", false) and root_visible.get("add_bed_button", false), "Root Inspector exposes cottage fields and tool buttons")
	check(not root_visible.get("furniture_type", true) and not root_visible.get("interaction_offset", true), "Root Inspector hides furniture-item fields")
	var item_visible := {}
	for property in bed.get_property_list():
		item_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	check(item_visible.get("furniture_type", false) and item_visible.get("object_id", false) and item_visible.get("interaction_offset", false), "Furniture Inspector exposes item fields")
	check(not item_visible.get("roof", true) and not item_visible.get("preview_interior", true) and not item_visible.get("add_bed_button", true), "Furniture Inspector hides cottage fields and tool buttons")
	discard(town)

func test_tool_button_callables_without_editor() -> void:
	var town := make_town()
	var cottage := new_cottage(town, "ToolCottage")
	var add_bed: Callable = cottage.get("add_bed_button")
	var add_table: Callable = cottage.get("add_table_button")
	var add_futon: Callable = cottage.get("add_futon_button")
	check(add_bed.is_valid() and add_table.is_valid() and add_futon.is_valid(), "Furniture buttons are valid callables")
	add_bed.call()
	add_table.call()
	add_futon.call()
	check(ids(cottage.room()) == ["bed", "table", "futon"], "Button callbacks add the three items when no editor undo is present, got %s" % [ids(cottage.room())])
	(cottage.get("clear_furniture_button") as Callable).call()
	check(cottage.room()["objects"].is_empty(), "Clear Furniture removes items")
	var load_player: Callable = cottage.get("load_player_button")
	load_player.call()
	check(cottage.site()["roomId"] == "engawa_cottage_kitchen" and cottage.facade() == "cottage", "Player original button sets ID and facade")
	check(bool(cottage.get("preview_interior")) and cottage.room()["objects"].size() == 4, "Player original button enables preview and adds four items")
	var load_next: Callable = cottage.get("load_neighbour_button")
	load_next.call()
	check(cottage.site()["roomId"] == "next_door" and cottage.facade() == "neighbour", "Neighbour original button sets ID and facade")
	check(cottage.room()["objects"].size() == 5 and ids(cottage.room()).has("futon"), "Neighbour original button adds the futon")
	discard(town)

func test_originals_match_existing_content() -> void:
	var town := make_town()
	var script := load(COTTAGE_SCRIPT)
	check(script.original_ids() == PackedStringArray(["engawa_cottage_kitchen", "next_door"]), "Both original room IDs are known")
	var authored: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://content/authored/rooms.json"))
	var authored_by_id := {}
	for raw_room in authored["rooms"]:
		authored_by_id[raw_room["id"]] = raw_room
	var player := script.make_original("engawa_cottage_kitchen", Vector2i(10, 4)) as Node2D
	var neighbour := script.make_original("next_door", Vector2i(26, 4)) as Node2D
	check(player != null and neighbour != null, "Factory creates both originals")
	town.add_child(player)
	town.add_child(neighbour)
	check(player.position == Vector2(320, 128) and neighbour.position == Vector2(832, 128), "Original origins are (10, 4) and (26, 4) in editor cells")
	check(player.site() == {"roomId": "engawa_cottage_kitchen", "origin": {"x": 10, "y": 4}}, "Player site()")
	check(neighbour.site() == {"roomId": "next_door", "origin": {"x": 26, "y": 4}}, "Neighbour site()")
	check(player.facade() == "cottage" and neighbour.facade() == "neighbour", "Original facades")
	check(not bool(player.get("preview_interior")) and not bool(neighbour.get("preview_interior")), "Factory keeps editor preview off")
	check(player.room_warnings().is_empty() and neighbour.room_warnings().is_empty(), "Both originals are warning-free")
	var player_room: Dictionary = player.room()
	var next_room: Dictionary = neighbour.room()
	check_room_valid(player_room, "engawa_cottage_kitchen")
	check_room_valid(next_room, "next_door")
	check(player_room["width"] == 8 and player_room["height"] == 6 and next_room["width"] == 8 and next_room["height"] == 6, "Original rooms stay 8 x 6")
	check(player_room["objects"] == normalized_objects(authored_by_id["engawa_cottage_kitchen"]["objects"]), "Player original matches existing authored furniture, got %s" % [player_room["objects"]])
	var authored_next := normalized_objects(authored_by_id["next_door"]["objects"])
	var original_next := authored_next.filter(func(obj: Dictionary) -> bool: return obj["id"] != "futon")
	check(original_next.size() == 4, "Fixture check: next_door has four original objects apart from the futon")
	check(next_room["objects"].slice(0, original_next.size()) == original_next, "Neighbour keeps the four original objects unchanged, got %s" % [next_room["objects"].slice(0, original_next.size())])
	check(next_room["objects"].size() == 5, "Neighbour has exactly four originals plus one futon")
	if authored_next.size() == 5:
		check(next_room["objects"] == authored_next, "If rooms.json already lists the futon, the neighbour room matches it exactly")
	var futon := object_by_id(next_room, "futon")
	check(futon == {
		"id": "futon",
		"position": {"x": 4, "y": 3},
		"interactionPoint": {"x": 4, "y": 5},
		"width": 2,
		"height": 2,
	}, "Neighbour futon is 2 x 2 at (4, 3) with interaction (4, 5), got %s" % [futon])
	# Futon art exists now; the fallback path is still verifiable in a copy without
	# the PNG. In either case the preview texture must be loadable and in-project.
	var futon_node := neighbour.get_node("futon") as Node2D
	check(futon_node != null and futon_node.get("furniture_type") == 4, "Futon is a real editable child node")
	var futon_texture: Texture2D = futon_node.call("_texture_for_kind", "futon")
	check(futon_texture != null, "Futon preview texture resolves")
	if ResourceLoader.exists(FUTON_PATH):
		check(futon_texture.resource_path == FUTON_PATH, "Futon uses original futon.png when present")
	else:
		check(futon_texture == load(BED_PATH), "Futon falls back to bed.png when futon.png is absent")
	# Template convention: every original ID is <template> or <template>_<number>.
	for obj in player_room["objects"] + next_room["objects"]:
		var object_id := String(obj["id"])
		var is_canonical := object_id in ["bed", "table", "kitchen_sink", "pot", "futon"]
		if not is_canonical:
			var cut := object_id.rfind("_")
			is_canonical = cut > 0 and object_id.substr(cut + 1).is_valid_int() and object_id.substr(0, cut) in ["bed", "table", "kitchen_sink", "pot", "futon"]
		check(is_canonical, "Original object ID follows template convention: %s" % object_id)
	# Direct apply_original_room rebuilds an existing cottage and returns a valid room.
	var copy := new_cottage(town, "Rebuilt")
	check(copy.apply_original_room("next_door") == true, "apply_original_room succeeds on an existing node")
	check(copy.room() == neighbour.room() and copy.facade() == "neighbour" and copy.get("room_id") == "next_door", "Rebuilt neighbour matches the factory layout")
	check(copy.room_warnings().is_empty(), "Rebuilt neighbour is warning-free")
	# Programmatic addition uses the same editable child shape.
	var extra := player.add_furniture("pot", Vector2i(3, 4), "pot_2") as Node2D
	check(extra != null and ids(player.room()).has("pot_2"), "Programmatic furniture uses explicit capability IDs")
	check(object_by_id(player.room(), "pot_2")["interactionPoint"] == {"x": 3, "y": 5}, "Programmatic pot gets its automatic front point")
	check(player.room_warnings().is_empty(), "Adding a pot in free floor keeps the original layout valid")
	check_room_valid(player.room(), "player plus pot_2")
	discard(town)

func test_editor_art_is_runtime_silent() -> void:
	var town := make_town()
	var cottage := new_cottage(town, "SilentCottage")
	cottage.set("position", Vector2(7 * 32, 10 * 32))
	cottage.set("preview_interior", true)
	cottage.apply_original_room("next_door", true)
	for frame in 3:
		await process_frame
	check(cottage.z_index == (10 + 8) * 4, "Runtime resets the editor preview depth to the play depth, got %d" % cottage.z_index)
	check(not cottage.is_processing(), "Runtime does not poll or refresh editor decoration")
	# No child Sprite2D/CanvasItem artwork is created for the preview. Calling the
	# draw override outside the editor must return before issuing draw commands;
	# otherwise Godot emits 'Drawing is only allowed inside NOTIFICATION_DRAW'.
	cottage._draw()
	var saw_item := false
	for child in cottage.get_children():
		check(child is Node2D and not (child is Sprite2D), "Furniture child is a logical Node2D, not preview art")
		child._draw()
		saw_item = true
	check(saw_item, "Furniture children exist for the runtime translator")
	check(cottage.room()["objects"].size() == 5, "Preview state does not change room data")
	# The snapshot of the original scene loaded without engine errors and the data
	# methods still work with preview toggled.
	cottage.set("preview_interior", false)
	check(cottage.room()["objects"].size() == 5 and cottage.facade() == "neighbour", "Data methods are independent of editor preview")
	discard(town)

func run() -> void:
	await test_editor_art_is_runtime_silent()
	test_site_facade_snapping()
	test_new_furniture_ids_footprints_ports()
	test_tool_button_callables_without_editor()
	test_originals_match_existing_content()
	if not failed:
		print("Engawa cottages passed")
	quit(1 if failed else 0)
