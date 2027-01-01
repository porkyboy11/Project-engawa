extends SceneTree
## Standalone checks for the Build & Buy node contract: facing/labels, fountain,
## blocked interaction placeholders, allowBlocked, outdoor objects and
## destination snapshot merging.
## Run in a disposable Godot project copy:
##   godot --headless --path src/Game --script tests/Game.IntegrationTests/object_nodes.gd

const COTTAGE_SCENE := "res://world/cottage.tscn"
const COTTAGE_SCRIPT := "res://world/cottage.gd"
const TOWN_SCRIPT := "res://world/town.gd"
const OUTDOOR_SCRIPT := "res://world/outdoor_object.gd"
const ART_SCRIPT := "res://world/object_art.gd"
const DESTINATION_SCRIPT := "res://world/destination.gd"
const KIND_ORDER := [
	"bed", "table", "kitchen_sink", "pot", "futon", "partition",
	"chair", "bench", "counter", "cupboard", "wardrobe", "fountain",
]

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

func make_real_town(map_size := Vector2i(12, 10)) -> Node2D:
	var town := Node2D.new()
	town.name = "Town"
	town.set_script(load(TOWN_SCRIPT))
	var ground := TileMapLayer.new()
	ground.name = "Ground"
	town.add_child(ground)
	var garden := TileMapLayer.new()
	garden.name = "Garden"
	town.add_child(garden)
	town.set("map_size", map_size)
	town.set("player_start", Vector2i(1, 1))
	town.set("aki_shore", Vector2i(map_size.x - 2, map_size.y - 2))
	root.add_child(town)
	return town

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

func warnings_contain(warnings: PackedStringArray, needle: String) -> bool:
	for warning in warnings:
		if String(warning).contains(needle):
			return true
	return false

func pos_of(obj: Dictionary) -> Vector2i:
	return Vector2i(int(obj["position"]["x"]), int(obj["position"]["y"]))

func port_of(obj: Dictionary) -> Vector2i:
	return Vector2i(int(obj["interactionPoint"]["x"]), int(obj["interactionPoint"]["y"]))

# --- Indoor furniture contract ---------------------------------------------

func test_kinds_fountain_and_preview() -> void:
	var script := load(COTTAGE_SCRIPT)
	check(Array(script.get("KIND_ORDER")) == KIND_ORDER, "KIND_ORDER appends fountain at index 11")
	check(Array(script.get("KIND_ORDER")).find("fountain") == 11, "Fountain is index 11")
	var furniture: Dictionary = script.get("FURNITURE")
	var fountain: Dictionary = furniture.get("fountain", {})
	check(String(fountain.get("title", "")) == "Fountain" and int(fountain.get("width", 0)) == 1 and int(fountain.get("height", 0)) == 1,
		"Fountain is a 1 x 1 titled furniture definition")

	var parent := make_parent()
	var cottage := new_cottage(parent, "PreviewCottage")
	check(cottage.get("add_fountain_button").is_valid(), "Add Fountain button is callable")
	(cottage.get("add_fountain_button") as Callable).call()
	var items: Array = cottage._furniture_children()
	check(items.size() == 1 and int(items[0].furniture_type) == 11, "Add Fountain creates furniture_type 11")
	var fountain_obj := object_by_id(cottage.room(), "fountain")
	check(not fountain_obj.is_empty() and int(fountain_obj["width"]) == 1 and int(fountain_obj["height"]) == 1,
		"Fountain exports as 1 x 1")
	var fountain_art: Texture2D = script.get("OBJECT_ART").texture("fountain", 0)
	var preview: Texture2D = cottage.call("_texture_for_kind", "fountain", 0)
	check(preview != null and fountain_art != null and preview == fountain_art, "Fountain preview uses object_art.texture(\"fountain\", facing)")

	var bench := cottage.add_furniture("bench", Vector2i(2, 2), "bench_preview", Vector2i(-1, -1), 1, "Garden bench") as Node2D
	check(bench != null, "Bench with facing and label can be added")
	var art: Script = load(ART_SCRIPT)
	check(cottage.call("_texture_for_kind", "bench", 1) == art.texture("bench", 1), "Directional preview uses object_art.texture(kind, facing)")
	var room: Dictionary = cottage.room()
	var bench_obj := object_by_id(room, "bench_preview")
	check(not bench_obj.is_empty(), "Bench is exported")
	if not bench_obj.is_empty():
		check(pos_of(bench_obj) == Vector2i(2, 2), "Bench stays at its top-left cell")
		check(int(bench_obj["width"]) == 1 and int(bench_obj["height"]) == 2, "Odd facing swaps footprint dimensions")
		check(int(bench_obj.get("facing", 0)) == 1, "Non-default facing is exported")
		check(String(bench_obj.get("label", "")) == "Garden bench", "Nonempty label is exported")
	var fountain_export := object_by_id(room, "fountain")
	check(not fountain_export.has("facing") and not fountain_export.has("label"), "Default facing and empty label keys are omitted")
	discard(parent)

func test_old_defaults_and_ports() -> void:
	var script := load(COTTAGE_SCRIPT)
	var parent := make_parent()
	var player: Node2D = script.make_original("engawa_cottage_kitchen", Vector2i(4, 4)) as Node2D
	parent.add_child(player)
	var room: Dictionary = player.room()
	check(not room.has("allowBlocked"), "Clean original room omits allowBlocked")
	var table := object_by_id(room, "table")
	check(port_of(table) == Vector2i(3, 3), "Old original custom port is unchanged, got %s" % [port_of(table)])
	check(not table.has("facing") and not table.has("label"), "Old original objects export no new keys")
	check(player.room_warnings().is_empty(), "Old original remains warning-free")

	var cottage := new_cottage(parent, "PortCottage")
	var table_node := cottage.add_furniture("table", Vector2i(3, 3)) as Node2D
	table_node.set("interaction_offset", Vector2i(0, -3))
	check(port_of(object_by_id(cottage.room(), "table")) == Vector2i(3, 5), "Invalid custom offset keeps old automatic fallback")
	table_node.set("interaction_offset", Vector2i(0, 1))
	var custom := object_by_id(cottage.room(), "table")
	check(port_of(custom) == Vector2i(3, 5), "Explicit adjacent interaction_offset is used")
	check(not cottage.room().has("allowBlocked"), "Valid custom port does not need allowBlocked")
	discard(parent)

func test_blocked_ports_keep_furniture() -> void:
	var parent := make_parent()
	var cottage := new_cottage(parent, "BlockedPortCottage")
	cottage.add_furniture("pot", Vector2i(0, 0), "pot_blocked")
	cottage.add_furniture("partition", Vector2i(1, 0))
	cottage.add_furniture("partition", Vector2i(0, 1))
	var room: Dictionary = cottage.room()
	var pot := object_by_id(room, "pot_blocked")
	check(not pot.is_empty(), "Blocked port keeps the object in room()")
	if not pot.is_empty():
		check(pos_of(pot) == Vector2i(0, 0), "Blocked pot keeps its cell")
		check(port_of(pot) == Vector2i(0, 0), "Blocked port exports own cell placeholder")
	check(bool(room.get("allowBlocked", false)), "Blocked placeholder adds allowBlocked")
	var warnings: PackedStringArray = cottage.room_warnings()
	check(not warnings_contain(warnings, "left out"), "Blocked port is advisory, not left out")
	check(warnings_contain(warnings, "placeholder"), "Blocked port warning mentions placeholder")
	discard(parent)

func test_advisory_access_and_solid_overlap() -> void:
	var parent := make_parent()
	var blocked := new_cottage(parent, "EntranceCottage")
	blocked.add_furniture("pot", Vector2i(3, 5))
	var blocked_room: Dictionary = blocked.room()
	check(bool(blocked_room.get("allowBlocked", false)), "Blocked entrance adds allowBlocked")
	check(object_by_id(blocked_room, "pot").size() > 0, "Blocked entrance keeps furniture")
	check(not warnings_contain(blocked.room_warnings(), "left out"), "Blocked entrance warning is advisory")

	var overlap := new_cottage(parent, "OverlapCottage")
	overlap.add_furniture("bed", Vector2i(0, 0))
	overlap.add_furniture("pot", Vector2i(0, 0))
	var overlap_room: Dictionary = overlap.room()
	check(object_by_id(overlap_room, "pot").is_empty(), "Solid overlap still leaves the later object out")
	check(warnings_contain(overlap.room_warnings(), "left out"), "Solid overlap warning blocks export")
	discard(parent)

# --- Outdoor objects --------------------------------------------------------

func test_outdoor_negative_rebase_facing_label() -> void:
	var town := make_real_town(Vector2i(10, 8))
	var ground := town.get_node("Ground") as TileMapLayer
	for y in range(-3, 2):
		for x in range(-3, 2):
			ground.set_cell(Vector2i(x, y), 0, Vector2i.ZERO)
	check(town.cottages().is_empty(), "No cottages by default")
	var empty: Dictionary = town.snapshot()
	check(not empty.has("outdoorObjects"), "Empty outdoorObjects key is omitted")
	check(not empty.has("destinations"), "Empty destinations key is omitted")

	var prop := (load(OUTDOOR_SCRIPT) as Script).new() as Node2D
	prop.furniture_type = 11
	prop.object_id = "fountain_spring"
	prop.object_label = "Spring fountain"
	prop.facing = 1
	prop.interaction_offset = Vector2i(-1, 0)
	prop.position = Vector2(-32, -32) # editor cell (-1, -1)
	town.add_child(prop)
	check(prop.position == Vector2(-32, -32), "Outdoor position stays on the 32 px grid")
	check(town.cottages().is_empty(), "Outdoor object is not treated as a cottage")
	check(not prop.has_method("room") and not prop.has_method("site"), "Outdoor object does not expose cottage contract methods")
	check(town.outdoor_objects().size() == 1, "Town finds direct outdoor children")

	var snapshot: Dictionary = town.snapshot()
	check(snapshot.has("outdoorObjects"), "Outdoor objects export under outdoorObjects")
	check(snapshot["interiors"].is_empty(), "Outdoor object does not create an interior")
	var outdoor: Array = snapshot.get("outdoorObjects", [])
	check(outdoor.size() == 1, "One outdoor object exported")
	if outdoor.size() == 1:
		var obj: Dictionary = outdoor[0]
		check(String(obj["id"]) == "fountain_spring", "Stable outdoor ID is preserved")
		check(pos_of(obj) == Vector2i(2, 2), "Outdoor position is rebased by negative origin, got %s" % [pos_of(obj)])
		check(port_of(obj) == Vector2i(1, 2), "Painted directional offset is rebased, got %s" % [port_of(obj)])
		check(int(obj.get("facing", 0)) == 1, "Outdoor nondefault facing exported")
		check(String(obj.get("label", "")) == "Spring fountain", "Outdoor label exported")
		check(int(obj["width"]) == 1 and int(obj["height"]) == 1, "Fountain is 1 x 1")
	discard(town)

func test_outdoor_auto_and_blocked_port() -> void:
	var town := make_real_town(Vector2i(10, 8))
	var bench := (load(OUTDOOR_SCRIPT) as Script).new() as Node2D
	bench.furniture_type = 7
	bench.object_id = "bench_garden"
	bench.position = Vector2(2, 2) * 32
	town.add_child(bench)
	var room_bench := {}
	for obj in town.snapshot().get("outdoorObjects", []):
		if String(obj["id"]) == "bench_garden":
			room_bench = obj
	check(not room_bench.is_empty(), "Automatic outdoor object exports")
	if not room_bench.is_empty():
		check(pos_of(room_bench) == Vector2i(2, 2), "Bench position")
		check(port_of(room_bench) == Vector2i(2, 3), "Automatic port prefers the front cell below, got %s" % [port_of(room_bench)])
		check(not room_bench.has("facing") and not room_bench.has("label"), "Outdoor default keys omitted")
	bench.facing = 1
	bench.object_label = "Garden bench"
	var rotated := {}
	for obj in town.snapshot().get("outdoorObjects", []):
		if String(obj["id"]) == "bench_garden":
			rotated = obj
	check(not rotated.is_empty() and int(rotated.get("width", 0)) == 1 and int(rotated.get("height", 0)) == 2,
		"Outdoor odd facing swaps dimensions")
	check(int(rotated.get("facing", 0)) == 1 and String(rotated.get("label", "")) == "Garden bench", "Outdoor facing and label export")

	# Water on all four neighbours forces the own-cell placeholder.
	var ground := town.get_node("Ground") as TileMapLayer
	var lonely := (load(OUTDOOR_SCRIPT) as Script).new() as Node2D
	lonely.furniture_type = 3
	lonely.object_id = "pot_cove"
	lonely.position = Vector2(7, 6) * 32
	town.add_child(lonely)
	for cell in [Vector2i(6, 6), Vector2i(8, 6), Vector2i(7, 5), Vector2i(7, 7)]:
		ground.set_cell(cell, 0, Vector2i(3, 0)) # water
	# Refresh branch used by the grid helper without relying on editor frames.
	var pot_obj := {}
	for obj in town.snapshot().get("outdoorObjects", []):
		if String(obj["id"]) == "pot_cove":
			pot_obj = obj
	check(not pot_obj.is_empty(), "Blocked outdoor port keeps the object")
	if not pot_obj.is_empty():
		check(port_of(pot_obj) == pos_of(pot_obj), "Blocked outdoor port exports own cell placeholder, got %s vs %s" % [port_of(pot_obj), pos_of(pot_obj)])
	var warnings: PackedStringArray = town.outdoor_warnings()
	check(not warnings_contain(warnings, "left out"), "Blocked outdoor port is advisory")
	check(warnings_contain(warnings, "placeholder"), "Blocked outdoor port warning explains placeholder")
	discard(town)

func test_outdoor_overlap_invalid() -> void:
	var town := make_real_town(Vector2i(10, 8))
	var first := (load(OUTDOOR_SCRIPT) as Script).new() as Node2D
	first.furniture_type = 3
	first.object_id = "pot_one"
	first.position = Vector2(3, 3) * 32
	town.add_child(first)
	var second := (load(OUTDOOR_SCRIPT) as Script).new() as Node2D
	second.furniture_type = 3
	second.object_id = "pot_two"
	second.position = Vector2(3, 3) * 32
	town.add_child(second)
	var exported: Array = town.snapshot().get("outdoorObjects", [])
	check(exported.size() == 1 and String(exported[0]["id"]) == "pot_one", "Overlapping outdoor solid object is left out")
	check(warnings_contain(town.outdoor_warnings(), "left out"), "Outdoor overlap warning blocks export")
	check(not town.paint_warnings().is_empty(), "Town.paint_warnings reports invalid outdoor overlap")
	discard(town)

# --- Destinations -----------------------------------------------------------

func test_destination_merge() -> void:
	var town := make_real_town(Vector2i(12, 10))
	var place := (load(DESTINATION_SCRIPT) as Script).new() as Node2D
	place.name = "TideGarden"
	place.set("destination_id", "tide_garden")
	place.set("display_name", "Tide Garden")
	place.position = Vector2(2, 2) * 32
	town.add_child(place)
	var snapshot: Dictionary = town.snapshot()
	check(snapshot.has("destinations"), "Destination entries are merged into snapshot")
	var entries: Array = snapshot.get("destinations", [])
	check(entries.size() == 1, "One destination entry")
	if entries.size() == 1:
		var entry: Dictionary = entries[0]
		check(String(entry.get("id", "")) == "tide_garden" and String(entry.get("name", "")) == "Tide Garden", "Destination ID and name")
		var arrivals: Array = entry.get("arrivals", [])
		check(arrivals.size() == 1 and int(arrivals[0]["x"]) == 3 and int(arrivals[0]["y"]) == 3,
			"Destination arrival is rebased by town origin, got %s" % [arrivals])
	check(not snapshot.has("outdoorObjects"), "Destination alone does not add outdoorObjects")
	discard(place)
	check(not town.snapshot().has("destinations"), "Empty destinations key is omitted")
	discard(town)

func run() -> void:
	test_kinds_fountain_and_preview()
	test_old_defaults_and_ports()
	test_blocked_ports_keep_furniture()
	test_advisory_access_and_solid_overlap()
	test_outdoor_negative_rebase_facing_label()
	test_outdoor_auto_and_blocked_port()
	test_outdoor_overlap_invalid()
	test_destination_merge()
	if not failed:
		print("Engawa object nodes passed")
	quit(1 if failed else 0)
