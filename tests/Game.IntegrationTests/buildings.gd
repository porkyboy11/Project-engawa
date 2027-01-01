extends SceneTree
## Standalone checks for the 5.2B hybrid building editor (multi-size cottages).
## Run in a disposable copy of the Godot project:
##   godot --headless --path src/Game --script tests/Game.IntegrationTests/buildings.gd
const COTTAGE_SCENE := "res://world/cottage.tscn"
const COTTAGE_SCRIPT := "res://world/cottage.gd"
const TOWN_SCRIPT := "res://world/town.gd"
const INSIDE_PATH := "res://assets/original/seaside/inside.png"
const HARBOUR_PATH := "res://assets/original/locales/cottage_harbour.png"
const CEDAR_PATH := "res://assets/original/locales/cottage_cedar.png"
const PLASTER_PATH := "res://assets/original/locales/cottage_plaster.png"

var failed := false
var checks := 0
var failures: Array[String] = []

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	checks += 1
	if not ok:
		failed = true
		failures.append(message)
		push_error(message)

func make_town() -> Node2D:
	var town := Node2D.new()
	town.name = "Town"
	root.add_child(town)
	return town

func make_real_town(map_size := Vector2i(60, 40)) -> Node2D:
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
	town.set("player_start", Vector2i(4, 2))
	town.set("aki_shore", Vector2i(40, 30))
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

func warnings_contain(warnings: PackedStringArray, needle: String) -> bool:
	for warning in warnings:
		if String(warning).contains(needle):
			return true
	return false

func check_room_valid(room: Dictionary, label: String) -> void:
	check(room.has("id") and room.has("width") and room.has("height") and room.has("objects"), "%s: room has contract keys" % label)
	var width := int(room.get("width", 0))
	var height := int(room.get("height", 0))
	check(width > 0 and height > 0, "%s: room has positive dimensions" % label)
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
		var partition := id == "partition" or id.begins_with("partition_")
		if partition:
			check(w == 1 and h == 1, "%s/%s: partition is 1 x 1" % [label, id])
		else:
			check(port.x >= 0 and port.y >= 0 and port.x < width and port.y < height, "%s/%s: interaction point inside room" % [label, id])
			check(not seen_ports.has(port), "%s/%s: interaction point is not reused" % [label, id])
			seen_ports[port] = true
			check(not (port.x >= cell.x and port.x < cell.x + w and port.y >= cell.y and port.y < cell.y + h), "%s/%s: interaction point is outside its own footprint" % [label, id])
		for previous in footprints:
			var other: Dictionary = previous
			var other_cell: Vector2i = other["cell"]
			var other_w: int = other["width"]
			var other_h: int = other["height"]
			var overlap := cell.x < other_cell.x + other_w and cell.x + w > other_cell.x and cell.y < other_cell.y + other_h and cell.y + h > other_cell.y
			check(not overlap, "%s/%s: does not overlap %s" % [label, id, other["id"]])
		footprints.append({"id": id, "cell": cell, "width": w, "height": h, "port": port})

func reachable_cells(room: Dictionary, start: Vector2i, extra_blocked: Array = []) -> Dictionary:
	var width := int(room["width"])
	var height := int(room["height"])
	var blocked := {}
	for point: Vector2i in extra_blocked:
		blocked[point] = true
	for obj in room["objects"]:
		var id := String(obj["id"])
		var partition := id == "partition" or id.begins_with("partition_")
		if partition:
			continue
		var cell := Vector2i(int(obj["position"]["x"]), int(obj["position"]["y"]))
		for dy in int(obj["height"]):
			for dx in int(obj["width"]):
				blocked[cell + Vector2i(dx, dy)] = true
	var reachable := {}
	if start.x < 0 or start.y < 0 or start.x >= width or start.y >= height or blocked.has(start):
		return reachable
	reachable[start] = true
	var frontier: Array[Vector2i] = [start]
	var head := 0
	while head < frontier.size():
		var current := frontier[head]
		head += 1
		for delta: Vector2i in [Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP]:
			var next := current + delta
			if next.x < 0 or next.y < 0 or next.x >= width or next.y >= height:
				continue
			if blocked.has(next) or reachable.has(next):
				continue
			reachable[next] = true
			frontier.append(next)
	return reachable

# --- Old contracts (default 10 x 8 shell) -----------------------------------

func test_old_contracts() -> void:
	var town := make_town()
	var house := new_cottage(town, "DefaultCottage")
	check(int(house.get("building_width")) == 10 and int(house.get("building_depth")) == 8, "Defaults are a 10 x 8 outer shell")
	check(int(house.get("entrance_x")) == 4 and String(house.get("building_name")) == "", "Default door is column 4 and no display name")
	check(String(house.get("purpose")) == "residential", "Default purpose is residential")
	check(int(house.get("floor_style")) == 0 and int(house.get("wall_style")) == 0, "Default finishes are 0 / 0")
	check((house.get("window_columns") as PackedInt32Array).is_empty() and (house.get("solid_columns") as PackedInt32Array).is_empty(), "No column overrides by default")
	check(house.get("FOOTPRINT_SIZE") == Vector2i(10, 8), "Legacy 10 x 8 FOOTPRINT_SIZE constant stays available")
	check(house.footprint_size() == Vector2i(10, 8) and house.floor_size() == Vector2i(8, 6), "Geometry helpers match the 10 x 8 shell")
	check(house.entrance_cell() == Vector2i(3, 5), "Default entrance floor cell is (3, 5)")
	check(house.site() == {"roomId": "default_cottage", "origin": {"x": 0, "y": 0}}, "Default site() is unchanged, got %s" % house.site())
	var room: Dictionary = house.room()
	check(room["width"] == 8 and room["height"] == 6, "Default room stays 8 x 6")
	check_room_valid(room, "default room")
	check(house.room_warnings().is_empty(), "Default cottage is warning-free, got %s" % [house.room_warnings()])
	check(house.facade_texture().resource_path == HARBOUR_PATH, "Default blue roof uses the original harbour facade")
	check(house.interior_texture().resource_path == INSIDE_PATH, "Default interior uses the original inside.png")
	house.set("roof", 1)
	check(house.facade_texture().resource_path == CEDAR_PATH, "Red roof keeps the original cedar facade")
	house.set("roof", 0)
	var plaster: Texture2D = load(PLASTER_PATH)
	house.set("facade_art", plaster)
	check(house.facade_texture() == plaster, "Facade Art is used unchanged on default dimensions")
	check(house.room_warnings().is_empty(), "Facade Art on default dimensions has no compatibility warning")
	house.set("use_facade_kit", true)
	house.set("roof_style", 2)
	house.set("front_style", 1)
	check(house.facade_texture().resource_path.ends_with("facade_kit_2_1.png"), "Facade Kit still picks the stored roof/front pair")
	house.set("use_facade_kit", false)
	check(house.facade_texture() == plaster, "Turning Facade Kit off restores Facade Art")
	house.set("facade_art", null)

	# Originals and their tool button keep the old 8 x 6 contract and reset
	# hybrid geometry so built-in homes never inherit a custom shell.
	var script := load(COTTAGE_SCRIPT)
	var player := script.make_original("engawa_cottage_kitchen", Vector2i(10, 4)) as Node2D
	var neighbour := script.make_original("next_door", Vector2i(26, 4)) as Node2D
	town.add_child(player)
	town.add_child(neighbour)
	check(player.site() == {"roomId": "engawa_cottage_kitchen", "origin": {"x": 10, "y": 4}}, "Player original keeps its old site()")
	check(neighbour.site() == {"roomId": "next_door", "origin": {"x": 26, "y": 4}}, "Neighbour original keeps its old site()")
	check(player.room()["width"] == 8 and player.room()["height"] == 6 and neighbour.room()["width"] == 8 and neighbour.room()["height"] == 6, "Originals stay 8 x 6")
	check(player.room_warnings().is_empty() and neighbour.room_warnings().is_empty(), "Originals stay warning-free")
	check(player.interior_texture().resource_path == INSIDE_PATH, "Original interior texture is the original asset")
	player.set("building_width", 14)
	player.set("building_depth", 10)
	player.set("entrance_x", 9)
	player.set("floor_style", 2)
	player.set("wall_style", 1)
	player.set("window_columns", PackedInt32Array([2]))
	(player.get("load_player_button") as Callable).call()
	check(player.room()["width"] == 8 and player.room()["height"] == 6, "Load Player Interior resets a custom shell to 8 x 6")
	check(player.site() == {"roomId": "engawa_cottage_kitchen", "origin": {"x": 10, "y": 4}}, "Load Player Interior clears site extras")
	check(player.interior_texture().resource_path == INSIDE_PATH, "Load Player Interior restores the original interior art")
	check(ids(player.room()).size() == 4, "Load Player Interior keeps the four original objects")
	discard(town)

# --- Mixed sizes, clamping, layout, entrance clearance and resizing ----------

func test_mixed_sizes_and_layout() -> void:
	var town := make_town()
	var house := new_cottage(town, "LongHall")
	house.set("building_width", 14)
	house.set("building_depth", 10)
	check(house.footprint_size() == Vector2i(14, 10), "14 x 10 footprint is accepted")
	check(house.floor_size() == Vector2i(12, 8), "Floor is outer minus a one-cell shell")
	check(house.room()["width"] == 12 and house.room()["height"] == 8, "room() exports actual 12 x 8 floor")
	check(house.site() == {"roomId": "long_hall", "origin": {"x": 0, "y": 0}}, "Size changes alone add no site extras")
	check(house.room_warnings().is_empty(), "Valid mixed-size empty hall is warning-free, got %s" % [house.room_warnings()])
	var facade: Texture2D = house.facade_texture()
	check(facade != null and facade.get_size() == Vector2(240, 192), "Custom exterior texture is 240 x 192, got %s" % (facade.get_size() if facade != null else "null"))
	check(facade.resource_path != HARBOUR_PATH, "Custom shell does not reuse/stretch the original facade")
	var inside: Texture2D = house.interior_texture()
	check(inside != null and inside.get_size() == Vector2(224, 160), "Custom interior texture is 224 x 160, got %s" % (inside.get_size() if inside != null else "null"))
	check(inside.resource_path != INSIDE_PATH, "Custom shell does not reuse/stretch the original interior")

	# Layout bounds follow the actual floor, including far cells.
	var far_bed := house.add_furniture("bed", Vector2i(10, 5)) as Node2D
	var far_pot := house.add_furniture("pot", Vector2i(11, 0)) as Node2D
	var far_sink := house.add_furniture("kitchen_sink", Vector2i(4, 0)) as Node2D
	check(far_bed != null and far_pot != null and far_sink != null, "Furniture can be added in mixed-size households")
	check(house.room_warnings().is_empty(), "Far furniture is reachable from the default door, got %s" % [house.room_warnings()])
	var room: Dictionary = house.room()
	check(object_by_id(room, "bed")["position"] == {"x": 10, "y": 5}, "Bed at (10, 5) fits the 12 x 8 floor")
	check(object_by_id(room, "pot")["position"] == {"x": 11, "y": 0}, "Pot at (11, 0) fits the 12 x 8 floor")
	check_room_valid(room, "mixed size furnished")
	var start: Vector2i = house.entrance_cell()
	var reachable := reachable_cells(room, start)
	for obj in room["objects"]:
		check(reachable.has(Vector2i(int(obj["interactionPoint"]["x"]), int(obj["interactionPoint"]["y"]))), "Mixed-size interaction point of %s is reachable from %s" % [obj["id"], start])
	var outside := house.add_furniture("pot", Vector2i(12, 0)) as Node2D
	check(outside != null and object_by_id(house.room(), "pot_2").is_empty(), "Furniture beyond x = 12 is left out of room()")
	check(warnings_contain(house.room_warnings(), "outside the 12 x 8 floor"), "Outside-floor warning uses the real floor size, got %s" % [house.room_warnings()])
	discard(outside)

	# Clamping bounds (6..24 wide, 6..20 deep, door 1..width - 2).
	house.set("building_width", 1)
	house.set("building_depth", 99)
	check(house.footprint_size() == Vector2i(6, 20), "Width clamps to 6 and depth to 20, got %s" % house.footprint_size())
	check(int(house.get("entrance_x")) == 4, "Shrinking width clamps the door column to width - 2")
	house.set("building_width", 24)
	house.set("building_depth", 20)
	house.set("entrance_x", 999)
	check(house.footprint_size() == Vector2i(24, 20), "Max 24 x 20 footprint is accepted")
	check(int(house.get("entrance_x")) == 22, "Door column clamps to width - 2 = 22")
	var max_facade: Texture2D = house.facade_texture()
	var max_inside: Texture2D = house.interior_texture()
	check(max_facade != null and max_facade.get_size() == Vector2(400, 352), "24 x 20 exterior is 400 x 352, got %s" % (max_facade.get_size() if max_facade != null else "null"))
	check(max_inside != null and max_inside.get_size() == Vector2(384, 320), "24 x 20 interior is 384 x 320, got %s" % (max_inside.get_size() if max_inside != null else "null"))
	house.set("building_depth", 2)
	check(house.footprint_size() == Vector2i(24, 6), "Depth clamps low to 6")

	# Resizing never deletes misplaced furniture; it returns when the shell grows.
	var resize := new_cottage(town, "Resizable")
	resize.set("building_width", 14)
	resize.set("building_depth", 10)
	var bed := resize.add_furniture("bed", Vector2i(10, 5)) as Node2D
	var pot := resize.add_furniture("pot", Vector2i(0, 0)) as Node2D
	check(bed != null and pot != null and object_by_id(resize.room(), "bed").size() > 0, "Far bed starts inside the 12 x 8 floor")
	resize.set("building_width", 8)
	resize.set("building_depth", 8)
	check(object_by_id(resize.room(), "bed").is_empty(), "Shrinking to 6 x 6 omits the misplaced bed from room()")
	check(warnings_contain(resize.room_warnings(), "outside the 6 x 6 floor"), "Shrinking warns about the misplaced bed")
	check(is_instance_valid(bed) and bed.get_parent() == resize and resize.get_node_or_null("bed") == bed, "Resize does not delete misplaced furniture nodes")
	check(resize._furniture_children().size() == 2, "Both furniture nodes survive the shrink")
	resize.set("building_width", 14)
	resize.set("building_depth", 10)
	check(object_by_id(resize.room(), "bed").size() > 0, "Growing the shell back returns the bed to room()")
	check(resize.room_warnings().is_empty(), "Grown-back layout is warning-free again, got %s" % [resize.room_warnings()])

	# Accessibility/reachability loops use the real floor and door cell.
	var walled := new_cottage(town, "Divided")
	walled.set("building_width", 14)
	walled.set("building_depth", 10)
	walled.set("entrance_x", 9)
	for y in 8:
		walled.add_furniture("partition", Vector2i(6, y))
	walled.add_furniture("pot", Vector2i(0, 0))
	var walled_warnings: PackedStringArray = walled.room_warnings()
	check(warnings_contain(walled_warnings, "Inaccessible area"), "Full-height 12 x 8 wall cuts off the left side, got %s" % [walled_warnings])
	check(warnings_contain(walled_warnings, "entrance at (8, 7)"), "Reachability warning names the moved entrance (8, 7), got %s" % [walled_warnings])
	check(not warnings_contain(walled_warnings, "(3, 5)"), "Old default entrance cell is not used for a custom shell")
	discard(town)

# --- Moved entrance and site metadata ---------------------------------------

func test_moved_entrance_and_site_metadata() -> void:
	var town := make_town()
	var house := new_cottage(town, "TideCafe")
	house.set("position", Vector2(3 * 32, 2 * 32))
	check(house.site() == {"roomId": "tide_cafe", "origin": {"x": 3, "y": 2}}, "Default site() omits optional fields")
	house.set("entrance_x", 5)
	check(house.entrance_cell() == Vector2i(4, 5), "Moved south door at column 5 gives floor cell (4, 5)")
	check(house.room()["width"] == 8 and house.room()["height"] == 6, "Moving the door keeps the 8 x 6 floor")
	var site: Dictionary = house.site()
	check(site.get("entranceX", -1) == 5, "site() adds entranceX when it differs from 4, got %s" % site)
	check(not site.has("purpose") and not site.has("displayName"), "Residential unnamed default omits purpose and displayName")
	house.set("entrance_x", 4)
	check(not house.site().has("entranceX"), "Returning the door to column 4 omits entranceX again")

	house.set("building_width", 16)
	house.set("building_depth", 12)
	house.set("entrance_x", 12)
	check(house.footprint_size() == Vector2i(16, 12) and house.floor_size() == Vector2i(14, 10), "16 x 12 shell has a 14 x 10 floor")
	check(house.entrance_cell() == Vector2i(11, 9), "Moved entrance floor cell follows width/depth, got %s" % house.entrance_cell())
	check(house.room()["width"] == 14 and house.room()["height"] == 10, "room() exports changed 14 x 10 floor")
	check(house.site().get("entranceX", -1) == 12, "site() reports the moved entrance column 12")

	# A blocking item warns at the moved entrance cell, not the old default.
	var blocker := house.add_furniture("pot", Vector2i(11, 9)) as Node2D
	check(blocker != null, "Pot occupies the moved entrance cell")
	var warnings: PackedStringArray = house.room_warnings()
	check(warnings_contain(warnings, "Blocked entrance") and warnings_contain(warnings, "(11, 9)"), "Blocked entrance warns at the moved cell, got %s" % [warnings])
	blocker.set_position(Vector2(1 * 32, 1 * 32)) # floor cell (0, 0), clear of the door
	check(house.room_warnings().is_empty(), "Moving furniture off the moved entrance clears the warning, got %s" % [house.room_warnings()])
	var old_door_pot := house.add_furniture("pot", Vector2i(3, 5)) as Node2D
	check(old_door_pot != null and house.room_warnings().is_empty(), "Old default door floor cell is ordinary floor when the door moved")
	discard(old_door_pot)

	# Purpose and display name export rules.
	for chosen in ["supermarket", "restaurant", "bar", "church", "public", "storage"]:
		house.set("purpose", chosen)
		check(house.site().get("purpose", "") == chosen, "Purpose %s is exported in site()" % chosen)
		check(house.room_warnings().is_empty(), "Purpose %s produces no warning" % chosen)
	house.set("purpose", "residential")
	check(not house.site().has("purpose"), "Residential purpose is omitted from site()")
	house.set("purpose", "factory")
	check(not house.site().has("purpose"), "Unknown purpose falls back to residential in site()")
	check(warnings_contain(house.room_warnings(), "Purpose 'factory'"), "Unknown purpose produces a warning")
	house.set("purpose", "restaurant")
	house.set("building_name", "  Tide Cafe  ")
	check(house.site().get("displayName", "") == "Tide Cafe", "Nonempty building_name exports trimmed displayName")
	house.set("building_name", "   ")
	check(not house.site().has("displayName"), "Whitespace-only building_name omits displayName")
	house.set("building_name", "Tide Cafe")

	# Snapping and origin stay 32 px cell based.
	house.set("position", Vector2(45, 70))
	check(house.position == Vector2(32, 64) and house.origin_cell() == Vector2i(1, 2), "Position snapping is unchanged for custom sizes")
	check(house.site().get("origin") == {"x": 1, "y": 2}, "site() origin uses the snapped top-left cell")
	discard(town)

# --- Column overrides, finishes, facade_art compatibility -------------------

func test_overrides_and_finishes() -> void:
	var town := make_town()
	var house := new_cottage(town, "OverrideHall")
	house.set("building_width", 14)
	house.set("building_depth", 10)
	house.set("entrance_x", 9)
	house.set("window_columns", PackedInt32Array([0, 2, 2, 3, 9, 12, 13, 14]))
	house.set("solid_columns", PackedInt32Array([3, 3, 9, 1, 20]))
	check(house.resolved_window_columns() == PackedInt32Array([2, 12]), "windows keep valid unique non-door columns and lose solid conflicts, got %s" % house.resolved_window_columns())
	check(house.resolved_solid_columns() == PackedInt32Array([1, 3]), "solid columns keep valid unique non-door entries, got %s" % house.resolved_solid_columns())
	var warnings: PackedStringArray = house.room_warnings()
	check(warnings_contain(warnings, "window_columns column 0") and warnings_contain(warnings, "outside 1..12"), "Out-of-range window column warns")
	check(warnings_contain(warnings, "window_columns column 2") and warnings_contain(warnings, "more than once"), "Duplicate window column warns")
	check(warnings_contain(warnings, "window_columns column 9") and warnings_contain(warnings, "door wins"), "Window column on the door warns and the door wins")
	check(warnings_contain(warnings, "window_columns column 3") and warnings_contain(warnings, "solid wall wins"), "Window overridden by a solid column warns")
	check(warnings_contain(warnings, "solid_columns column 3") and warnings_contain(warnings, "more than once"), "Duplicate solid column warns")
	check(warnings_contain(warnings, "solid_columns column 9") and warnings_contain(warnings, "door wins"), "Solid column on the door warns and the door wins")
	check(warnings_contain(warnings, "solid_columns column 20"), "Out-of-range solid column warns")
	check(warnings_contain(house._editor_warnings(), "window_columns column 0"), "Editor warnings include building override warnings")
	check(not warnings_contain(warnings, "left out"), "Column warnings do not block room export")
	var facade: Texture2D = house.facade_texture()
	check(facade != null and facade.get_size() == Vector2(240, 192), "Override facade still uses the 14 x 10 exterior size")
	check(ids(house.room()).is_empty() and house.room()["width"] == 12, "Column overrides do not change room data")

	# Overrides alone trigger the modular exterior even on the default shell.
	var mod := new_cottage(town, "ModularDefault")
	mod.set("window_columns", PackedInt32Array([2]))
	var mod_facade: Texture2D = mod.facade_texture()
	check(mod_facade != null and mod_facade.get_size() == Vector2(176, 160), "Column overrides on 10 x 8 still produce a 176 x 160 modular facade")
	check(mod_facade.resource_path != HARBOUR_PATH, "Column overrides switch away from the locked original facade")
	check(mod.interior_texture().resource_path == INSIDE_PATH, "Column overrides do not change the default interior artwork")

	# floor_style / wall_style 0..2 clamp and drive the modular interior.
	mod.set("floor_style", 9)
	mod.set("wall_style", -4)
	check(int(mod.get("floor_style")) == 2 and int(mod.get("wall_style")) == 0, "Floor/wall styles clamp to 0..2")
	check(int(mod.get("roof_style")) == 0 and int(mod.get("front_style")) == 0, "Existing Facade Kit styles still default to 0")
	mod.set("floor_style", 1)
	mod.set("wall_style", 2)
	var styled_inside: Texture2D = mod.interior_texture()
	check(styled_inside != null and styled_inside.get_size() == Vector2(160, 128), "Custom finishes on 10 x 8 keep the 160 x 128 interior size")
	check(styled_inside.resource_path != INSIDE_PATH, "Custom floor/wall finishes use modular interior art")
	mod.set("floor_style", 0)
	mod.set("wall_style", 0)
	mod.set("window_columns", PackedInt32Array())
	check(mod.interior_texture().resource_path == INSIDE_PATH and mod.facade_texture().resource_path == HARBOUR_PATH, "Returning to defaults restores original facade and interior assets")

	# Custom geometry uses roof_style/front_style through the modular exterior.
	house.set("roof_style", 2)
	house.set("front_style", 1)
	var styled_facade: Texture2D = house.facade_texture()
	check(styled_facade != null and styled_facade.get_size() == Vector2(240, 192), "Custom shell uses roof/front styles in the modular exterior")
	check(house.facade_texture() != null and house.facade_texture().get_size() == Vector2(240, 192), "Repeated facade_texture() stays valid")

	# facade_art is kept but never stretched onto custom dimensions.
	var art := new_cottage(town, "ArtHouse")
	var plaster: Texture2D = load(PLASTER_PATH)
	art.set("facade_art", plaster)
	check(art.facade_texture() == plaster, "Facade Art works on the unchanged shell")
	art.set("building_width", 14)
	var art_warnings: PackedStringArray = art.room_warnings()
	check(warnings_contain(art_warnings, "Facade Art") and warnings_contain(art_warnings, "not stretched"), "Custom width warns that Facade Art is incompatible and not stretched, got %s" % [art_warnings])
	check(art.facade_texture() != plaster and art.facade_texture().get_size() == Vector2(240, 160), "Custom width draws modular facade instead of stretching Facade Art")
	check(art.get("facade_art") == plaster, "Incompatible Facade Art stays stored for when dimensions return")
	art.set("building_width", 10)
	check(art.facade_texture() == plaster and art.room_warnings().is_empty(), "Default width restores Facade Art and clears the warning")
	art.set("entrance_x", 5)
	var moved_warnings: PackedStringArray = art.room_warnings()
	check(warnings_contain(moved_warnings, "Facade Art"), "Moved entrance also warns about incompatible Facade Art")
	check(art.facade_texture() != plaster, "Moved entrance does not stretch Facade Art")
	art.set("entrance_x", 4)
	art.set("window_columns", PackedInt32Array([2]))
	check(warnings_contain(art.room_warnings(), "Facade Art"), "Column overrides also warn about incompatible Facade Art")
	art.set("window_columns", PackedInt32Array())
	discard(town)

# --- Additional furniture templates (indices 6..10) -------------------------

func test_new_furniture_templates() -> void:
	var town := make_town()
	var house := new_cottage(town, "FurnishedShop")
	var script := load(COTTAGE_SCRIPT)
	var expected := {
		"chair": {"index": 6, "width": 1, "height": 1},
		"bench": {"index": 7, "width": 2, "height": 1},
		"counter": {"index": 8, "width": 2, "height": 1},
		"cupboard": {"index": 9, "width": 1, "height": 1},
		"wardrobe": {"index": 10, "width": 2, "height": 1},
	}
	var order: Array = Array(script.get("KIND_ORDER"))
	check(order == [
		"bed", "table", "kitchen_sink", "pot", "futon", "partition",
		"chair", "bench", "counter", "cupboard", "wardrobe", "fountain",
	], "KIND_ORDER preserves the original indices and appends the fountain, got %s" % [order])
	var definitions: Dictionary = script.get("FURNITURE")
	for kind in expected:
		var spec: Dictionary = expected[kind]
		check(int(order.find(kind)) == int(spec["index"]), "%s is KIND_ORDER index %d" % [kind, int(spec["index"])])
		var definition: Dictionary = definitions.get(kind, {})
		check(int(definition.get("width", 0)) == int(spec["width"]) and int(definition.get("height", 0)) == int(spec["height"]),
			"%s footprint is %d x %d, got %s" % [kind, int(spec["width"]), int(spec["height"]), definition])
		var preview_texture: Texture2D = house.call("_texture_for_kind", kind)
		check(preview_texture != null and preview_texture.resource_path == "res://assets/original/seaside/%s.png" % kind,
			"%s preview uses its own PNG, got %s" % [kind, preview_texture.resource_path if preview_texture != null else "<null>"])

	# Root Inspector shows the new Add buttons; furniture items hide them.
	var root_visible := {}
	for property in house.get_property_list():
		root_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	var new_buttons := [
		"add_chair_button", "add_bench_button", "add_counter_button",
		"add_cupboard_button", "add_wardrobe_button",
	]
	for button_name in new_buttons:
		check(root_visible.get(button_name, false), "Root Inspector exposes %s" % button_name)
		var callback: Callable = house.get(button_name)
		check(callback.is_valid(), "%s is a valid callable" % button_name)
	# The Add buttons place all five new kinds with normal interaction ports.
	for button_name in new_buttons:
		(house.get(button_name) as Callable).call()
	var room: Dictionary = house.room()
	check(house._furniture_children().size() == 5, "The five new Add buttons create five furniture nodes, got %d" % house._furniture_children().size())
	check(house.room_warnings().is_empty(), "The five new templates lay out cleanly on the 8 x 6 floor, got %s" % [house.room_warnings()])
	check_room_valid(room, "new templates")
	for kind in expected:
		var spec: Dictionary = expected[kind]
		var obj := object_by_id(room, kind)
		check(not obj.is_empty(), "%s is exported by room()" % kind)
		if not obj.is_empty():
			check(int(obj["width"]) == int(spec["width"]) and int(obj["height"]) == int(spec["height"]), "%s exports its %d x %d footprint" % [kind, int(spec["width"]), int(spec["height"])])
			var cell := Vector2i(int(obj["position"]["x"]), int(obj["position"]["y"]))
			var port := Vector2i(int(obj["interactionPoint"]["x"]), int(obj["interactionPoint"]["y"]))
			check(port != cell, "%s gets a real adjacent interaction point, not a partition placeholder" % kind)
			check(not (port.x >= cell.x and port.x < cell.x + int(spec["width"]) and port.y >= cell.y and port.y < cell.y + int(spec["height"])),
				"%s interaction point is outside its footprint" % kind)
	var item_visible := {}
	var sample_item: Node2D = house._furniture_children()[0]
	for property in sample_item.get_property_list():
		item_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	for button_name in new_buttons:
		check(not item_visible.get(button_name, true), "Furniture Inspector hides %s" % button_name)
	check(int(sample_item.get("furniture_type")) == 6 and item_visible.get("furniture_type", false), "New furniture_type 6 is editable on the item")

	# The new kinds work on custom shells too.
	var big := new_cottage(town, "BigShop")
	big.set("building_width", 14)
	big.set("building_depth", 10)
	big.set("entrance_x", 9)
	var wardrobe := big.add_furniture("wardrobe", Vector2i(10, 7)) as Node2D
	check(wardrobe != null, "Wardrobe can be placed at the far corner of a 12 x 8 floor")
	var big_room: Dictionary = big.room()
	check(object_by_id(big_room, "wardrobe")["position"] == {"x": 10, "y": 7}, "Far wardrobe exports its actual cell")
	check(big.room_warnings().is_empty(), "Far wardrobe layout is reachable from the moved entrance, got %s" % [big.room_warnings()])
	discard(town)

# --- Town integration: textures, plants, snapshot and household report -----

func test_town_integration() -> void:
	var town := make_real_town()
	check(town.get_node_or_null("Ground") != null and town.get_node_or_null("Garden") != null, "Town test harness has its paint layers")
	var hall := new_cottage(town, "TownHall")
	hall.set("room_id", "town_hall")
	hall.set("position", Vector2(2 * 32, 2 * 32))
	hall.set("building_width", 14)
	hall.set("building_depth", 10)
	hall.set("entrance_x", 9)
	hall.set("purpose", "supermarket")
	hall.set("building_name", "Harbour Market")
	hall.set("floor_style", 1)
	hall.set("wall_style", 2)
	var plain := new_cottage(town, "PlainHouse")
	plain.set("room_id", "plain_house")
	plain.set("position", Vector2(20 * 32, 2 * 32))
	var town_facade: Texture2D = town.house_texture("town_hall")
	var town_inside: Texture2D = town.interior_texture("town_hall")
	check(town_facade != null and town_facade.get_size() == Vector2(240, 192) and town_facade.resource_path != HARBOUR_PATH, "Town.house_texture uses the custom cottage facade")
	check(town_inside != null and town_inside.get_size() == Vector2(224, 160), "Town.interior_texture uses the custom cottage interior")
	check(town_inside.get_size() == Vector2(224, 160), "Town interior texture matches the custom footprint")
	check(town.interior_texture("plain_house").resource_path == INSIDE_PATH, "Town interior texture keeps inside.png for unchanged defaults")
	check(town.interior_texture("no_such_room").resource_path == INSIDE_PATH, "Town interior texture falls back to inside.png")
	check(town.house_texture("plain_house").resource_path == HARBOUR_PATH, "Town house_texture keeps original fallback artwork")
	check(town.house_texture("no_such_room").resource_path == HARBOUR_PATH, "Town house_texture fallback for missing rooms is unchanged")

	# Plant masking follows each house's actual footprint, including resized shells.
	var garden := town.get_node("Garden") as TileMapLayer
	var inside_extra := Vector2i(12, 10)
	var inside_old := Vector2i(3, 3)
	var outside := Vector2i(16, 10)
	for cell: Vector2i in [inside_extra, inside_old, outside]:
		garden.set_cell(cell, 0, Vector2i(0, 0))
	town._refresh()
	check(town._plants.has(inside_extra) and town._plants.has(inside_old) and town._plants.has(outside), "Plants exist under and beside the house")
	check(not town._plants[inside_extra].visible, "A 14 x 10 house hides plants in its wider footprint")
	check(not town._plants[inside_old].visible and town._plants[outside].visible, "Plant masking still hides the old footprint and shows outside cells")
	hall.set("building_width", 10)
	hall.set("building_depth", 8)
	town._refresh()
	check(town._plants[inside_extra].visible, "Shrinking the house uncovers the plant that is no longer under it")

	# Snapshot reports site extras and actual floor sizes without touching defaults.
	hall.set("building_width", 14)
	hall.set("building_depth", 10)
	hall.set("entrance_x", 9)
	town._refresh()
	var snapshot: Dictionary = town.snapshot()
	var sites_by_id := {}
	for raw_site in snapshot["cottages"]:
		sites_by_id[String(raw_site["roomId"])] = raw_site
	var hall_site: Dictionary = sites_by_id.get("town_hall", {})
	check(hall_site.get("entranceX", -1) == 9, "Snapshot site reports moved entranceX")
	check(hall_site.get("purpose", "") == "supermarket", "Snapshot site reports purpose")
	check(hall_site.get("displayName", "") == "Harbour Market", "Snapshot site reports displayName")
	check(int(hall_site["origin"]["x"]) == 2 and int(hall_site["origin"]["y"]) == 2, "Snapshot site origin is normalized")
	var plain_site: Dictionary = sites_by_id.get("plain_house", {})
	check(not plain_site.has("entranceX") and not plain_site.has("purpose") and not plain_site.has("displayName"), "Default snapshot site keeps the old keys only")
	var interiors_by_id := {}
	for room_def in snapshot["interiors"]:
		interiors_by_id[String(room_def["id"])] = room_def
	check(int(interiors_by_id["town_hall"]["width"]) == 12 and int(interiors_by_id["town_hall"]["height"]) == 8, "Snapshot interior reports the real 12 x 8 floor")
	check(int(interiors_by_id["plain_house"]["width"]) == 8 and int(interiors_by_id["plain_house"]["height"]) == 6, "Snapshot default interior stays 8 x 6")

	# Household report still reads the dynamic room and required objects.
	var report_house := new_cottage(town, "TideCafe")
	report_house.set("room_id", "tide_cafe")
	report_house.set("position", Vector2(34 * 32, 20 * 32))
	report_house.set("building_width", 12)
	report_house.set("building_depth", 10)
	report_house.set("entrance_x", 7)
	report_house.set("purpose", "restaurant")
	report_house.set("building_name", "Tide Cafe")
	report_house.add_furniture("table", Vector2i(0, 0), "table")
	report_house.add_furniture("kitchen_sink", Vector2i(2, 0), "kitchen_sink")
	report_house.add_furniture("bed", Vector2i(8, 5), "bed")
	report_house.set("starting_food", 3)
	var spec: Resource = load("res://world/resident_spec.gd").new()
	spec.set("resident_id", "yui")
	spec.set("display_name", "Yui")
	spec.set("bed_id", "bed")
	(report_house.get("residents") as Array).append(spec)
	check(report_house.room_warnings().is_empty(), "Custom household layout is warning-free, got %s" % [report_house.room_warnings()])
	var report: Dictionary = report_house.household_report({})
	check(bool(report.get("present", false)) and report.get("entry", {}).get("roomId", "") == "tide_cafe", "Household report accepts a custom 10 x 8 floor, got %s" % [report])
	check((report.get("entry", {}).get("residents", []) as Array).size() == 1 and int(report["entry"]["food"]) == 3, "Household report keeps residents and food")
	check((report.get("warnings", PackedStringArray()) as PackedStringArray).is_empty(), "Household report has no warnings, got %s" % [report.get("warnings", PackedStringArray())])
	discard(town)

func report() -> void:
	var status := "passed" if not failed else "FAILED"
	print("Buildings report: %d checks, %d failure(s) - %s" % [checks, failures.size(), status])
	for message in failures:
		print("  FAIL: %s" % message)

func run() -> void:
	test_old_contracts()
	test_mixed_sizes_and_layout()
	test_moved_entrance_and_site_metadata()
	test_overrides_and_finishes()
	test_new_furniture_templates()
	test_town_integration()
	report()
	if not failed:
		print("Engawa buildings passed")
	quit(1 if failed else 0)
