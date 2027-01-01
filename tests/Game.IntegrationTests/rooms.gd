extends SceneTree
## Standalone headless probe for room layouts inside the fixed 10 x 8 cottage:
## shoji partitions, contiguous walls, doorway gaps, accessibility warnings and
## the ready-to-use SeasideHouse preset. Run from the repository root (or pass
## an absolute path to --script):
##   godot --headless --path src/Game --script ../../tests/Game.IntegrationTests/rooms.gd

const COTTAGE_SCENE := "res://world/cottage.tscn"
const COTTAGE_SCRIPT := "res://world/cottage.gd"
const HOUSE_PRESET := "res://world/presets/seaside_house.tscn"
const PARTITION_ART := "res://assets/original/seaside/partition.png"
const ENTRANCE := Vector2i(3, 5)
const KIND_ORDER := ["bed", "table", "kitchen_sink", "pot", "futon", "partition", "chair", "bench", "counter", "cupboard", "wardrobe", "fountain"]

var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func make_parent(node_name := "Town") -> Node2D:
	var parent := Node2D.new()
	parent.name = node_name
	root.add_child(parent)
	return parent

func discard(node: Node) -> void:
	if node != null and is_instance_valid(node):
		if node.get_parent() != null:
			node.get_parent().remove_child(node)
		node.free()

func new_cottage(parent: Node, node_name := "Cottage") -> Node2D:
	var cottage := (load(COTTAGE_SCENE) as PackedScene).instantiate() as Node2D
	cottage.name = node_name
	parent.add_child(cottage)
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

func object_ids_of_kind(room: Dictionary, kind: String) -> Array:
	var out := []
	for obj in room["objects"]:
		var object_id := String(obj["id"])
		var template := "kitchen_sink" if object_id.begins_with("kitchen_sink") else object_id.split("_")[0]
		if template == kind:
			out.append(obj)
	return out

func cell_of(obj: Dictionary) -> Vector2i:
	return Vector2i(int(obj["position"]["x"]), int(obj["position"]["y"]))

func port_of(obj: Dictionary) -> Vector2i:
	return Vector2i(int(obj["interactionPoint"]["x"]), int(obj["interactionPoint"]["y"]))

func template_of(object_id: String) -> String:
	return "kitchen_sink" if object_id.begins_with("kitchen_sink") else object_id.split("_")[0]

func check_room_valid(room: Dictionary, label: String) -> void:
	check(room.has("id") and room.has("width") and room.has("height") and room.has("objects"), "%s: room has the contract keys" % label)
	var width := int(room.get("width", 0))
	var height := int(room.get("height", 0))
	check(width == 8 and height == 6, "%s: room stays 8 x 6, got %d x %d" % [label, width, height])
	check(not String(room.get("id", "")).is_empty(), "%s: room id is non-empty" % label)
	var seen_ids := {}
	var seen_ports := {}
	var footprints: Array = []
	for raw in room.get("objects", []):
		var obj: Dictionary = raw
		var id := String(obj.get("id", ""))
		var cell := cell_of(obj)
		var port := port_of(obj)
		var w := int(obj.get("width", 0))
		var h := int(obj.get("height", 0))
		check(not id.is_empty() and not seen_ids.has(id), "%s: unique object id '%s'" % [label, id])
		seen_ids[id] = true
		var template := template_of(id)
		check(template in KIND_ORDER, "%s/%s: template '%s' is known" % [label, id, template])
		check(id == template or (id.begins_with(template + "_") and id.substr(template.length() + 1).is_valid_int()),
			"%s/%s: id follows <template> or <template>_<number>" % [label, id])
		check(w > 0 and h > 0, "%s/%s: positive footprint" % [label, id])
		check(cell.x >= 0 and cell.y >= 0 and cell.x + w <= width and cell.y + h <= height,
			"%s/%s: footprint inside room" % [label, id])
		var is_partition := template == "partition"
		if is_partition:
			# Simulation ignores the partition marker: it is only the partition's
			# own cell, so it never takes part in floor-port uniqueness or adjacency.
			check(w == 1 and h == 1, "%s/%s: partition footprint is 1 x 1" % [label, id])
			check(port == cell, "%s/%s: partition placeholder is its own cell %s, got %s" % [label, id, cell, port])
		else:
			check(port.x >= 0 and port.y >= 0 and port.x < width and port.y < height,
				"%s/%s: interaction point inside room" % [label, id])
			check(not seen_ports.has(port), "%s/%s: interaction point (%d, %d) is not reused" % [label, id, port.x, port.y])
			seen_ports[port] = true
			var dx := maxi(maxi(cell.x - port.x, 0), port.x - (cell.x + w - 1))
			var dy := maxi(maxi(cell.y - port.y, 0), port.y - (cell.y + h - 1))
			check(dx + dy == 1, "%s/%s: interaction point (%d, %d) is adjacent to its footprint at %s" % [label, id, port.x, port.y, cell])
			check(not (port.x >= cell.x and port.x < cell.x + w and port.y >= cell.y and port.y < cell.y + h),
				"%s/%s: interaction point is outside its own footprint" % [label, id])
		for previous in footprints:
			var other_cell: Vector2i = previous["cell"]
			var other_w: int = previous["width"]
			var other_h: int = previous["height"]
			var overlap := cell.x < other_cell.x + other_w and cell.x + w > other_cell.x and cell.y < other_cell.y + other_h and cell.y + h > other_cell.y
			check(not overlap, "%s/%s: does not overlap %s" % [label, id, previous["id"]])
			if not is_partition:
				check(not (port.x >= other_cell.x and port.x < other_cell.x + other_w and port.y >= other_cell.y and port.y < other_cell.y + other_h),
					"%s/%s: its point clears %s" % [label, id, previous["id"]])
			if not bool(previous["is_partition"]):
				check(not (previous["port"].x >= cell.x and previous["port"].x < cell.x + w and previous["port"].y >= cell.y and previous["port"].y < cell.y + h),
					"%s/%s: it does not cover %s's point" % [label, id, previous["id"]])
		footprints.append({"id": id, "cell": cell, "width": w, "height": h, "port": port, "is_partition": is_partition})

func reachable_cells(room: Dictionary, start: Vector2i, extra_blocked: Array = []) -> Dictionary:
	var blocked := {}
	for extra in extra_blocked:
		blocked[extra] = true
	for raw in room["objects"]:
		var obj: Dictionary = raw
		var cell := cell_of(obj)
		for dy in range(int(obj["height"])):
			for dx in range(int(obj["width"])):
				blocked[cell + Vector2i(dx, dy)] = true
	var reachable := {}
	if start.x < 0 or start.y < 0 or start.x >= int(room["width"]) or start.y >= int(room["height"]) or blocked.has(start):
		return reachable
	reachable[start] = true
	var frontier: Array[Vector2i] = [start]
	var head := 0
	while head < frontier.size():
		var current := frontier[head]
		head += 1
		for delta: Vector2i in [Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP]:
			var next := current + delta
			if next.x < 0 or next.y < 0 or next.x >= int(room["width"]) or next.y >= int(room["height"]):
				continue
			if blocked.has(next) or reachable.has(next):
				continue
			reachable[next] = true
			frontier.append(next)
	return reachable

func warnings_contain(warnings: PackedStringArray, fragment: String) -> bool:
	for warning in warnings:
		if warning.contains(fragment):
			return true
	return false

# --- Tests ------------------------------------------------------------------

func test_partition_kind_button_and_preview() -> void:
	var script := load(COTTAGE_SCRIPT)
	check(Array(script.get("KIND_ORDER")) == KIND_ORDER, "Partition is appended to KIND_ORDER at index 5, got %s" % [script.get("KIND_ORDER")])
	check(int(script.get("KIND_ORDER").find("partition")) == 5, "Existing furniture indices 0-4 stay unchanged")
	var furniture: Dictionary = script.get("FURNITURE")
	check(furniture.has("partition"), "Partition is a furniture type")
	var definition: Dictionary = furniture.get("partition", {})
	check(int(definition.get("width", 0)) == 1 and int(definition.get("height", 0)) == 1, "Partition footprint is 1 x 1")
	check(String(definition.get("title", "")) == "Partition", "Partition has a clear Inspector title")

	var parent := make_parent()
	var cottage := new_cottage(parent, "PartitionCottage")
	var add_partition: Callable = cottage.get("add_partition_button")
	check(add_partition.is_valid(), "Add Partition button is a valid callable")
	add_partition.call()
	add_partition.call()
	var items: Array = cottage.call("_furniture_children")
	check(items.size() == 2, "Add Partition is repeatable, got %d children" % items.size())
	check(items[0].name == &"partition" and items[1].name == &"partition_2", "Repeated partitions get numeric node names")
	check(int(items[0].get("furniture_type")) == 5 and int(items[1].get("furniture_type")) == 5, "Partition uses appended furniture_type 5")
	check(items[0].position == Vector2(32, 32) and items[1].position == Vector2(64, 32), "Partitions use the standard floor-cell origin, got %s and %s" % [items[0].position, items[1].position])
	check(items[0].get("interaction_offset") == Vector2i(-1, -1), "New partitions start with the automatic interaction offset")
	# Interaction Offset is ignored for partitions: no fallback warning, no custom flag.
	items[0].set("interaction_offset", Vector2i(5, 5))

	var room: Dictionary = cottage.room()
	check(ids(room) == ["partition", "partition_2"], "Repeated partition IDs are unique and capability-safe, got %s" % [ids(room)])
	check(cottage.room_warnings().is_empty(), "Two adjacent partitions on free floor are warning-free, got %s" % [cottage.room_warnings()])
	check_room_valid(room, "repeated partitions")
	var first := object_by_id(room, "partition")
	check(first["width"] == 1 and first["height"] == 1 and cell_of(first) == Vector2i(0, 0), "First partition exports its 1 x 1 footprint")
	check(port_of(first) == Vector2i(0, 0), "First partition placeholder is its own cell, got %s" % [first["interactionPoint"]])
	check(port_of(object_by_id(room, "partition_2")) == Vector2i(1, 0), "Second partition placeholder is its own cell too")
	check(template_of("partition_2") == "partition", "Suffixed partition IDs keep the template prefix")

	var root_visible := {}
	for property in cottage.get_property_list():
		root_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	check(root_visible.get("add_partition_button", false), "Root Inspector exposes Add Partition")
	check(not root_visible.get("furniture_type", true), "Root Inspector still hides item fields")
	var item_visible := {}
	for property in items[0].get_property_list():
		item_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	check(item_visible.get("furniture_type", false) and item_visible.get("interaction_offset", false), "Partition item Inspector exposes item fields")
	check(not item_visible.get("add_partition_button", true), "Partition item Inspector hides root tools")

	# Preview texture is loaded, warm and sized for the bottom-16 footprint.
	var texture: Texture2D = cottage.call("_texture_for_kind", "partition")
	check(texture != null, "Partition preview texture resolves")
	if texture != null:
		check(texture.resource_path == PARTITION_ART, "Partition preview uses the original seaside partition art, got %s" % texture.resource_path)
		check(texture.get_width() == 16 and texture.get_height() == 32, "Partition art is 16 x 32 pixels, got %s" % [texture.get_size()])
		check(texture.get_width() * 2 == 32, "Partition art doubles to one 32 px cell wide")
		# Bottom 16 pixels sit on the footprint cell; top 16 pixels rise above it.
		check(texture.get_height() == 32, "Bottom 16 source pixels map to the 32 px footprint at 2x scale")
		var image := texture.get_image()
		if image != null:
			if image.is_compressed():
				image.decompress()
			image.convert(Image.FORMAT_RGBA8)
			var opaque := true
			for y in range(0, 32):
				for x in range(16):
					if image.get_pixel(x, y).a < 0.999:
						opaque = false
			check(opaque, "Partition art is opaque so contiguous wall pieces never show seams")
	discard(parent)

func test_contiguous_walls_and_doorway_gaps() -> void:
	var parent := make_parent()
	var cottage := new_cottage(parent, "WallCottage")
	var wall_cells: Array[Vector2i] = []
	for x in [0, 1, 2, 4, 5, 6, 7]:
		wall_cells.append(Vector2i(x, 2))
	var nodes: Array[Node2D] = []
	for cell in wall_cells:
		var node: Node2D = cottage.add_furniture("partition", cell)
		check(node != null, "Partition at %s can be added" % cell)
		nodes.append(node)
	var room: Dictionary = cottage.room()
	check(room["objects"].size() == 7, "Seven wall segments export with a one-cell doorway gap at (3, 2), got %d" % room["objects"].size())
	check_room_valid(room, "wall with doorway")
	check(cottage.room_warnings().is_empty(), "A gap in the partition wall is a doorway: no warnings, got %s" % [cottage.room_warnings()])
	var exported_partitions := object_ids_of_kind(room, "partition")
	check(exported_partitions.size() == 7, "Every wall segment is exported as a partition object")
	var cells := {}
	for obj in exported_partitions:
		cells[cell_of(obj)] = true
		check(port_of(obj) == cell_of(obj), "Partition %s writes its own cell as the schema placeholder" % obj["id"])
	check(cells.size() == 7 and not cells.has(Vector2i(3, 2)), "Doorway cell (3, 2) stays empty")
	var reachable := reachable_cells(room, ENTRANCE)
	check(reachable.has(Vector2i(3, 0)) and reachable.has(Vector2i(0, 5)) and reachable.has(Vector2i(7, 5)),
		"Both sides of the partition wall are reachable through the gap")
	# The gap is the only way across the wall.
	var sealed := reachable_cells(room, ENTRANCE, [Vector2i(3, 2)])
	check(not sealed.has(Vector2i(3, 0)), "Without the gap the wall separates the upper area")

	# Close the gap: a fully contiguous solid wall still exports every segment.
	var gap_node: Node2D = cottage.add_furniture("partition", Vector2i(3, 2))
	var solid_room: Dictionary = cottage.room()
	check(cottage.call("_furniture_children").size() == 8, "All eight wall cells are editable children")
	check(solid_room["objects"].size() == 8, "A contiguous solid wall keeps every segment, got %d" % solid_room["objects"].size())
	check(gap_node != null and ids(solid_room) == ["partition", "partition_2", "partition_3", "partition_4", "partition_5", "partition_6", "partition_7", "partition_8"],
		"Wall IDs stay sequential, got %s" % [ids(solid_room)])
	check_room_valid(solid_room, "solid wall")
	var solid_warnings: PackedStringArray = cottage.room_warnings()
	check(not warnings_contain(solid_warnings, "left out"), "Contiguous partitions are never dropped or asked to compete for floor ports: %s" % [solid_warnings])
	check(warnings_contain(solid_warnings, "Inaccessible area"), "A wall with no doorway warns about the cut-off area: %s" % [solid_warnings])
	check(warnings_contain(solid_warnings, "unreachable"), "Accessibility warning explains the area is unreachable")
	for obj in object_ids_of_kind(solid_room, "partition"):
		check(port_of(obj) == cell_of(obj), "Solid wall segment %s keeps its own-cell placeholder" % obj["id"])
	# Re-open the gap by deleting the extra partition.
	cottage.remove_child(gap_node)
	gap_node.free()
	check(cottage.room_warnings().is_empty(), "Deleting the gap-filling partition restores the doorway, got %s" % [cottage.room_warnings()])
	discard(parent)

func test_partitions_never_compete_or_drop() -> void:
	var parent := make_parent()

	# A partition with all four neighbours made of partitions still exports.
	var surrounded := new_cottage(parent, "SurroundedCottage")
	var cross: Array[Vector2i] = [Vector2i(2, 2), Vector2i(1, 2), Vector2i(3, 2), Vector2i(2, 1), Vector2i(2, 3)]
	for cell in cross:
		surrounded.add_furniture("partition", cell)
	var cross_room: Dictionary = surrounded.room()
	check(cross_room["objects"].size() == 5, "A partition surrounded on all four sides by partitions is never omitted, got %d objects" % cross_room["objects"].size())
	check(surrounded.room_warnings().is_empty(), "A partition block in open floor leaves the room accessible, got %s" % [surrounded.room_warnings()])
	for obj in object_ids_of_kind(cross_room, "partition"):
		check(port_of(obj) == cell_of(obj), "Surrounded partition %s keeps its own-cell placeholder" % obj["id"])
	check_room_valid(cross_room, "surrounded partition")

	# Even filling every floor cell with partitions exports all 48 segments.
	var full := new_cottage(parent, "FullPartitionCottage")
	for y in range(6):
		for x in range(8):
			full.add_furniture("partition", Vector2i(x, y))
	var full_room: Dictionary = full.room()
	check(full_room["objects"].size() == 48, "All 48 partition cells export with own-cell placeholders, got %d" % full_room["objects"].size())
	var full_warnings: PackedStringArray = full.room_warnings()
	check(not warnings_contain(full_warnings, "left out"), "Partitions are never dropped for lacking floor ports: %s" % [full_warnings])
	check(warnings_contain(full_warnings, "Blocked entrance"), "A fully partitioned room reports the blocked entrance: %s" % [full_warnings])
	for obj in object_ids_of_kind(full_room, "partition"):
		check(port_of(obj) == cell_of(obj), "Full-room partition %s keeps its own-cell placeholder" % obj["id"])
	check_room_valid(full_room, "full partition room")

	# Walls do not reserve floor ports: a real pot may use the cell right next
	# to a partition when its automatic order selects it.
	var ports := new_cottage(parent, "FixturePortCottage")
	ports.add_furniture("partition", Vector2i(0, 0))
	ports.add_furniture("pot", Vector2i(1, 0))
	ports.add_furniture("pot", Vector2i(1, 1))
	ports.add_furniture("partition", Vector2i(1, 2))
	var ports_room: Dictionary = ports.room()
	check(ports_room["objects"].size() == 4, "Wall + fixtures layout exports all four objects, got %d" % ports_room["objects"].size())
	check(ports.room_warnings().is_empty(), "Wall + fixtures layout is warning-free, got %s" % [ports.room_warnings()])
	var pot_a := object_by_id(ports_room, "pot")
	var pot_b := object_by_id(ports_room, "pot_2")
	check(port_of(pot_a) == Vector2i(2, 0), "First pot keeps its original automatic port (2, 0), got %s" % [pot_a.get("interactionPoint")])
	check(port_of(pot_b) == Vector2i(0, 1), "Second pot keeps its original automatic port (0, 1) beside a partition, got %s" % [pot_b.get("interactionPoint")])
	check(port_of(object_by_id(ports_room, "partition")) == Vector2i(0, 0), "First wall placeholder stays at its own cell")
	check(port_of(object_by_id(ports_room, "partition_2")) == Vector2i(1, 2), "Second wall placeholder stays at its own cell")
	check_room_valid(ports_room, "fixture ports beside partitions")
	discard(parent)

func test_inaccessible_rooms_furniture_and_blocked_entrance() -> void:
	var parent := make_parent()

	# A full wall cuts off a furnished upper room; opening a gap reconnects it.
	var sealed_cottage := new_cottage(parent, "SealedCottage")
	sealed_cottage.add_furniture("bed", Vector2i(0, 0))
	sealed_cottage.add_furniture("futon", Vector2i(6, 0))
	var wall: Array[Node2D] = []
	for x in range(8):
		wall.append(sealed_cottage.add_furniture("partition", Vector2i(x, 3)))
	var sealed_room: Dictionary = sealed_cottage.room()
	check_room_valid(sealed_room, "sealed upper room")
	check(object_by_id(sealed_room, "bed").size() > 0 and object_by_id(sealed_room, "futon").size() > 0, "Furniture in the cut-off room still exports")
	var sealed_warnings: PackedStringArray = sealed_cottage.room_warnings()
	check(warnings_contain(sealed_warnings, "Inaccessible furniture 'bed'"), "Bed in the cut-off room is flagged: %s" % [sealed_warnings])
	check(warnings_contain(sealed_warnings, "Inaccessible furniture 'futon'"), "Futon in the cut-off room is flagged: %s" % [sealed_warnings])
	check(warnings_contain(sealed_warnings, "Inaccessible area"), "The cut-off room itself is flagged: %s" % [sealed_warnings])
	check(not warnings_contain(sealed_warnings, "left out"), "Accessibility warnings do not drop valid furniture")
	var doorway := wall[4]
	sealed_cottage.remove_child(doorway)
	doorway.free()
	check(sealed_cottage.room_warnings().is_empty(), "A one-cell doorway gap makes both furnished areas accessible, got %s" % [sealed_cottage.room_warnings()])

	# Blocked entrance by regular furniture.
	var blocked := new_cottage(parent, "BlockedCottage")
	var pot: Node2D = blocked.add_furniture("pot", Vector2i(3, 5))
	var blocked_warnings: PackedStringArray = blocked.room_warnings()
	check(warnings_contain(blocked_warnings, "Blocked entrance"), "Furniture on (3, 5) warns about the blocked entrance: %s" % [blocked_warnings])
	check(warnings_contain(blocked_warnings, "(3, 5)"), "Blocked entrance warning names the entrance cell")
	check(blocked.room()["objects"].size() == 1, "Blocked entrance still exports the room data for validation")
	check_room_valid(blocked.room(), "blocked entrance")
	pot.set("position", Vector2(32, 32)) # cell (0, 0)
	check(blocked.room_warnings().is_empty(), "Moving the pot clear of the entrance resolves the warning, got %s" % [blocked.room_warnings()])

	# Blocked entrance by a partition.
	var blocked_by_wall := new_cottage(parent, "BlockedByWallCottage")
	blocked_by_wall.add_furniture("partition", Vector2i(3, 5))
	var wall_warnings: PackedStringArray = blocked_by_wall.room_warnings()
	check(warnings_contain(wall_warnings, "Blocked entrance") and warnings_contain(wall_warnings, "'partition'"),
		"A partition on (3, 5) warns about the blocked entrance: %s" % [wall_warnings])
	check_room_valid(blocked_by_wall.room(), "blocked entrance partition")

	# Existing originals stay untouched and warning-free.
	var script := load(COTTAGE_SCRIPT)
	var player: Node2D = script.make_original("engawa_cottage_kitchen", Vector2i(4, 4)) as Node2D
	var neighbour: Node2D = script.make_original("next_door", Vector2i(16, 4)) as Node2D
	check(player != null and neighbour != null, "Original cottages still build")
	if player != null and neighbour != null:
		parent.add_child(player)
		parent.add_child(neighbour)
		check(player.room_warnings().is_empty() and neighbour.room_warnings().is_empty(), "Original layouts remain warning-free, got %s / %s" % [player.room_warnings(), neighbour.room_warnings()])
		check(player.room()["objects"].size() == 4 and neighbour.room()["objects"].size() == 5, "Original furniture counts are unchanged")
		check_room_valid(player.room(), "engawa_cottage_kitchen")
		check_room_valid(neighbour.room(), "next_door")
	discard(parent)

func test_seaside_house_preset() -> void:
	var packed := load(HOUSE_PRESET) as PackedScene
	check(packed != null, "SeasideHouse preset scene loads")
	if packed == null:
		return
	var parent := make_parent()
	var house := packed.instantiate() as Node2D
	check(house != null, "SeasideHouse instantiates as a Node2D cottage")
	if house == null:
		discard(parent)
		return
	check(house.get_script() == load(COTTAGE_SCRIPT), "SeasideHouse is a cottage, not a new shell type")
	check(house.name == &"SeasideHouse", "Preset root keeps its readable name, got %s" % house.name)
	check(String(house.get("room_id")) == "", "Preset leaves Room ID empty for automatic naming")
	check(house.resolved_room_id() == "seaside_house", "Auto room ID is snake_case from the node name, got %s" % house.resolved_room_id())
	check(house.get("FOOTPRINT_SIZE") == Vector2i(10, 8), "Preset keeps the 10 x 8 shell")
	check(house.room()["width"] == 8 and house.room()["height"] == 6, "Preset room stays 8 x 6")
	check(bool(house.get("preview_interior")), "Preset opens with Preview Interior on for authoring")
	# Distinct facade from the three playable homes (harbour, cedar, farmhouse).
	var facade: Texture2D = house.facade_texture()
	check(facade != null and facade.resource_path == "res://assets/original/locales/cottage_plaster.png",
		"Preset uses the unused plaster facade, got %s" % (facade.resource_path if facade != null else "<null>"))
	for other_path in [
		"res://assets/original/locales/cottage_harbour.png",
		"res://assets/original/locales/cottage_cedar.png",
		"res://assets/original/locales/cottage_farmhouse.png",
	]:
		check(facade != null and facade.resource_path != other_path, "Facade differs from %s" % other_path)

	parent.add_child(house)
	# Dragging is native movement snapped to 32 px editor cells.
	house.set("position", Vector2(45, 70))
	check(house.position == Vector2(32, 64), "Preset drags/snaps to 32 px cells, got %s" % house.position)
	check(house.origin_cell() == Vector2i(1, 2), "Preset reports its top-left editor cell")
	check(house.site() == {"roomId": "seaside_house", "origin": {"x": 1, "y": 2}}, "Preset site() uses the auto room ID, got %s" % house.site())
	house.set("room_id", "custom_room")
	check(house.resolved_room_id() == "custom_room" and house.site()["roomId"] == "custom_room", "Explicit Room ID overrides the automatic preset ID")
	house.set("room_id", "")
	check(house.resolved_room_id() == "seaside_house", "Clearing Room ID returns the preset to its automatic ID")
	check(house.room_warnings().is_empty(), "Preset layout is warning-free, got %s" % [house.room_warnings()])

	var room: Dictionary = house.room()
	check_room_valid(room, "seaside_house")
	check(room["objects"].size() == 11, "Preset exports 11 objects (6 furniture + 5 wall segments), got %d" % room["objects"].size())
	var partitions := object_ids_of_kind(room, "partition")
	check(partitions.size() == 5, "Preset has five real partition segments, got %d" % partitions.size())
	var wall_cells := {}
	for obj in partitions:
		wall_cells[cell_of(obj)] = true
		check(int(obj["width"]) == 1 and int(obj["height"]) == 1, "Partition %s is 1 x 1" % obj["id"])
	var expected_wall := [Vector2i(4, 0), Vector2i(4, 1), Vector2i(4, 2), Vector2i(4, 4), Vector2i(4, 5)]
	check(wall_cells.size() == 5 and expected_wall.all(func(cell: Vector2i) -> bool: return wall_cells.has(cell)),
		"Preset wall occupies column x=4 with a doorway gap at (4, 3), got %s" % [wall_cells.keys()])
	check(not wall_cells.has(Vector2i(4, 3)), "Doorway gap at (4, 3) is a real empty cell")

	# Two distinct furnished areas.
	var expected_furniture := {
		"kitchen_sink": Vector2i(0, 0),
		"table": Vector2i(0, 2),
		"pot": Vector2i(2, 0),
		"pot_2": Vector2i(5, 0),
		"bed": Vector2i(6, 0),
		"futon": Vector2i(5, 4),
	}
	for id in expected_furniture:
		var obj := object_by_id(room, id)
		check(not obj.is_empty(), "Preset contains %s" % id)
		if not obj.is_empty():
			check(cell_of(obj) == expected_furniture[id], "Preset %s is at %s, got %s" % [id, expected_furniture[id], cell_of(obj)])
	# Left area: sink at (0, 0), table at (0, 2). Right area: bed at (6, 0), futon at (5, 4).
	check(object_by_id(room, "table")["width"] == 2 and object_by_id(room, "table")["height"] == 2, "Table is 2 x 2")
	check(object_by_id(room, "bed")["width"] == 2 and object_by_id(room, "bed")["height"] == 3, "Bed is 2 x 3")
	check(object_by_id(room, "futon")["width"] == 2 and object_by_id(room, "futon")["height"] == 2, "Futon is 2 x 2")
	var reachable := reachable_cells(room, ENTRANCE)
	for point in [Vector2i(0, 5), Vector2i(3, 0), Vector2i(5, 3), Vector2i(7, 5), Vector2i(4, 3)]:
		check(reachable.has(point), "Entrance reaches %s through the doorway" % point)
	for id in expected_furniture:
		var obj := object_by_id(room, id)
		if not obj.is_empty():
			check(reachable.has(port_of(obj)), "Interaction point of %s is reachable from the entrance" % id)
	# Sealing the doorway separates the right-hand sleeping area from the entrance.
	var sealed := reachable_cells(room, ENTRANCE, [Vector2i(4, 3)])
	check(sealed.has(Vector2i(0, 5)), "Kitchen area stays reachable without crossing the doorway")
	check(not sealed.has(Vector2i(5, 3)) and not sealed.has(Vector2i(7, 5)), "Sleeping area is cut off when the doorway is sealed")
	# Every wall segment exports its own cell as the ignored schema placeholder.
	for obj in partitions:
		check(port_of(obj) == cell_of(obj), "Preset %s placeholder is its own cell" % obj["id"])
	discard(parent)

func test_blank_cottage_option() -> void:
	var parent := make_parent()
	var blank := new_cottage(parent, "HarbourRoom")
	check(String(blank.get("room_id")) == "", "Blank cottage.tscn starts without an explicit ID")
	check(blank.resolved_room_id() == "harbour_room", "Blank cottage derives its ID from the chosen node name")
	check(blank.room()["objects"].is_empty(), "Blank cottage.tscn starts empty and customizable")
	check(not bool(blank.get("preview_interior")), "Blank cottage keeps Preview Interior off until requested")
	check(blank.room_warnings().is_empty(), "Blank cottage has no warnings")
	check(blank.room()["width"] == 8 and blank.room()["height"] == 6, "Blank option keeps the fixed 8 x 6 floor")
	# A custom room combines partitions and furniture through the same tools.
	blank.add_furniture("partition", Vector2i(4, 0))
	blank.add_furniture("partition", Vector2i(4, 1))
	blank.add_furniture("partition", Vector2i(4, 3))
	blank.add_furniture("partition", Vector2i(4, 4))
	blank.add_furniture("pot", Vector2i(0, 0))
	blank.add_furniture("pot", Vector2i(7, 5))
	var room: Dictionary = blank.room()
	check(room["objects"].size() == 6, "Blank cottage accepts custom wall + furniture layouts, got %d" % room["objects"].size())
	check(blank.room_warnings().is_empty(), "Custom blank layout with a doorway is valid, got %s" % [blank.room_warnings()])
	check_room_valid(room, "blank custom room")
	discard(parent)

func test_preset_runtime_is_silent() -> void:
	var parent := make_parent("RuntimeTown")
	var house := (load(HOUSE_PRESET) as PackedScene).instantiate() as Node2D
	parent.add_child(house)
	for frame in 3:
		await process_frame
	check(house.z_index == (house.origin_cell().y + 8) * 4, "Runtime resets editor preview depth, got %d" % house.z_index)
	check(not house.is_processing(), "Runtime preset does not poll editor decoration")
	house._draw()
	var saw_partition := false
	for child in house.get_children():
		check(child is Node2D and not (child is Sprite2D), "Preset children are logical Node2D furniture, not baked sprites")
		child._draw()
		if int(child.get("furniture_type")) == 5:
			saw_partition = true
	check(saw_partition, "Preset keeps editable partition children for the runtime translator")
	check(house.room()["objects"].size() == 11, "Preview state does not change exported preset data")
	discard(parent)

func run() -> void:
	await test_preset_runtime_is_silent()
	test_partition_kind_button_and_preview()
	test_contiguous_walls_and_doorway_gaps()
	test_partitions_never_compete_or_drop()
	test_inaccessible_rooms_furniture_and_blocked_entrance()
	test_seaside_house_preset()
	test_blank_cottage_option()
	if not failed:
		print("Engawa rooms passed")
	quit(1 if failed else 0)
