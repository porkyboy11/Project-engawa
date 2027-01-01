extends SceneTree
## Standalone headless probe for M5.1 authoring: Inspector household editing on
## extra cottages, town.snapshot()["households"], warnings, duplication ownership
## and the facade kit controls. Run from the repository root (or
## pass an absolute path to --script). Import once after adding
## res://world/resident_spec.gd so its class_name registers:
##   godot --headless --path src/Game --script ../../tests/Game.IntegrationTests/authoring.gd

const TOWN_SCENE := "res://world/town.tscn"
const COTTAGE_SCENE := "res://world/cottage.tscn"
const HOUSE_PRESET := "res://world/presets/seaside_house.tscn"
const RESIDENT_SCRIPT := "res://world/resident_spec.gd"
const CORE_ROOMS := ["engawa_cottage_kitchen", "next_door", "third_cottage"]

var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func discard(node: Node) -> void:
	if node != null and is_instance_valid(node):
		if node.get_parent() != null:
			node.get_parent().remove_child(node)
		node.free()

func make_town() -> Node:
	return (load(TOWN_SCENE) as PackedScene).instantiate()

func make_house(town: Node, node_name := "SeasideHouse", cell := Vector2i(46, 12)) -> Node2D:
	var house := (load(HOUSE_PRESET) as PackedScene).instantiate() as Node2D
	house.name = node_name
	house.position = Vector2(cell * 32)
	town.add_child(house)
	return house

func make_spec(id: String, display: String, bed: String, appearance := 0, interest := "garden", hunger := 30, thirst := 35) -> Resource:
	var spec: Resource = (load(RESIDENT_SCRIPT) as Script).new()
	spec.set("resident_id", id)
	spec.set("display_name", display)
	spec.set("bed_id", bed)
	spec.set("appearance", appearance)
	spec.set("interest", interest)
	spec.set("hunger", hunger)
	spec.set("thirst", thirst)
	return spec

func warnings_contain(warnings: PackedStringArray, fragment: String) -> bool:
	for warning in warnings:
		if warning.contains(fragment):
			return true
	return false

# --- Tests ------------------------------------------------------------------

func test_blank_town_unchanged() -> void:
	var town := make_town()
	var snapshot: Dictionary = town.snapshot()
	check(not snapshot.has("households"), "Stock town snapshot has no households key")
	var keys: Array = snapshot.keys()
	keys.sort()
	check(keys == ["beach", "cottages", "ground", "interiors", "props", "spawn"], "Stock town snapshot keeps its original keys, got %s" % [keys])
	var rooms := []
	for site in snapshot["cottages"]:
		rooms.append(site["roomId"])
	check(rooms == CORE_ROOMS, "Three core homes and IDs are preserved, got %s" % [rooms])
	check(town.households().is_empty(), "Stock town exposes no authored households")
	check(town.household_warnings().is_empty(), "Stock town has no household warnings, got %s" % [town.household_warnings()])
	check(town.paint_warnings().is_empty(), "Stock town paint_warnings stays empty")
	# An extra empty cottage is still not a household.
	var blank := (load(COTTAGE_SCENE) as PackedScene).instantiate() as Node2D
	blank.name = "HarbourRoom"
	town.add_child(blank)
	var with_blank: Dictionary = town.snapshot()
	check(not with_blank.has("households"), "Empty extra cottage does not add households")
	check(town.households().is_empty() and town.household_warnings().is_empty(), "Empty extra cottage has no household or warnings")
	check(with_blank["cottages"].size() == 4 and with_blank["interiors"].size() == 4, "Blank cottage still exports as an ordinary room")
	discard(town)

func test_new_household_with_preset() -> void:
	var town := make_town()
	root.add_child(town)
	var house := make_house(town)
	check(house.resolved_room_id() == "seaside_house", "Preset keeps the automatic ID seaside_house")
	check(town.households().is_empty() and not town.snapshot().has("households"), "Preset without residents has no household")
	house.set("starting_food", 18)
	check(not town.snapshot().has("households"), "Starting Food alone does not create a household")
	var food_only: PackedStringArray = town.household_warnings()
	check(food_only.size() == 1 and food_only[0].contains("ignored until"), "Food without residents is explained, got %s" % [food_only])
	check(town.paint_warnings().is_empty(), "Food without residents is advisory, not a blocker")

	house.residents.append(make_spec("yui", "Yui", "bed", 3, "garden", 40, 45))
	house.residents.append(make_spec("taro", "Taro", "futon", 7, "shore", 20, 12))
	var snapshot: Dictionary = town.snapshot()
	check(snapshot.has("households"), "Snapshot adds households once a household is authored")
	var expected := {
		"roomId": "seaside_house",
		"food": 18,
		"residents": [
			{"id": "yui", "name": "Yui", "bedId": "bed", "appearance": 3, "interest": "garden", "hunger": 40, "thirst": 45},
			{"id": "taro", "name": "Taro", "bedId": "futon", "appearance": 7, "interest": "shore", "hunger": 20, "thirst": 12},
		],
	}
	check(snapshot["households"] == [expected], "Household matches the contract exactly, got %s" % [snapshot["households"]])
	var entry: Dictionary = snapshot["households"][0]
	var entry_keys: Array = entry.keys()
	entry_keys.sort()
	check(entry_keys == ["food", "residents", "roomId"], "Household keys are roomId, food, residents; got %s" % [entry_keys])
	check(typeof(entry["roomId"]) == TYPE_STRING and typeof(entry["food"]) == TYPE_INT, "Household roomId is String and food is int")
	for resident in entry["residents"]:
		check(typeof(resident["id"]) == TYPE_STRING and typeof(resident["name"]) == TYPE_STRING and typeof(resident["bedId"]) == TYPE_STRING and typeof(resident["interest"]) == TYPE_STRING, "Resident text fields are Strings")
		check(typeof(resident["appearance"]) == TYPE_INT and typeof(resident["hunger"]) == TYPE_INT and typeof(resident["thirst"]) == TYPE_INT, "Resident numeric fields are ints")
		var resident_keys: Array = resident.keys()
		resident_keys.sort()
		check(resident_keys == ["appearance", "bedId", "hunger", "id", "interest", "name", "thirst"], "Resident keys match the contract, got %s" % [resident_keys])
	check(town.household_warnings().is_empty(), "Valid household has no warnings, got %s" % [town.household_warnings()])
	check(town.paint_warnings().is_empty(), "Valid household leaves paint_warnings empty, got %s" % [town.paint_warnings()])
	check(house._editor_warnings().is_empty(), "Valid household cottage has no editor warnings, got %s" % [house._editor_warnings()])
	var cottage_ids := []
	for site in snapshot["cottages"]:
		cottage_ids.append(site["roomId"])
	check(cottage_ids == CORE_ROOMS + ["seaside_house"], "Core homes stay ahead of the extra cottage, got %s" % [cottage_ids])
	# Zero food is still a valid household.
	house.set("starting_food", 0)
	check(town.snapshot()["households"][0]["food"] == 0 and town.household_warnings().is_empty(), "Food 0 is valid and warning-free")
	discard(town)

func test_core_homes_ignore_household_fields() -> void:
	var town := make_town()
	var player_home := town.get_node("PlayerCottage") as Node2D
	var before: Dictionary = town.snapshot()
	player_home.residents.append(make_spec("yui", "Yui", "bed", 2, "garden", 10, 10))
	player_home.set("starting_food", 12)
	var after: Dictionary = town.snapshot()
	check(not after.has("households"), "Core home never becomes an authored household")
	check(after == before, "Core home snapshot stays unchanged with household fields set")
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings.size() == 1 and warnings[0].contains("built-in homes"), "Setting household fields on a core home warns, got %s" % [warnings])
	check(town.paint_warnings().size() == 1 and town.paint_warnings()[0].contains("built-in homes"), "Core home household fields block export")
	check(before["cottages"] == after["cottages"] and before["interiors"] == after["interiors"], "Core sites and interiors are untouched")
	player_home.residents.clear()
	player_home.set("starting_food", 0)
	check(town.household_warnings().is_empty() and town.paint_warnings().is_empty(), "Clearing core home fields restores a clean town")
	check(not town.snapshot().has("households"), "Cleared town snapshot drops households again")
	discard(town)

func test_missing_table_and_sink() -> void:
	var town := make_town()
	var blank := (load(COTTAGE_SCENE) as PackedScene).instantiate() as Node2D
	blank.name = "HillHouse"
	town.add_child(blank)
	blank.residents.append(make_spec("nori", "Nori", "bed", 1, "shore", 12, 13))
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings.size() == 1 and warnings[0].contains("'table'") and warnings[0].contains("'kitchen_sink'"), "Missing table and sink are both named, got %s" % [warnings])
	check(town.households().is_empty() and not town.snapshot().has("households"), "Household without table/sink is left out")
	check(town.paint_warnings().size() == 1, "Missing table/sink blocks export")
	# Renaming away the preset's table removes the stable ID even though a table footprint remains.
	var no_table := (load(HOUSE_PRESET) as PackedScene).instantiate() as Node2D
	no_table.name = "NoTableHouse"
	var table_node := no_table.get_node("table") as Node2D
	no_table.remove_child(table_node)
	table_node.free()
	no_table.residents.append(make_spec("nori", "Nori", "bed", 1, "shore", 12, 13))
	town.add_child(no_table)
	var warnings2: PackedStringArray = town.household_warnings()
	var found_table := false
	for warning in warnings2:
		if warning.contains("NoTableHouse") and warning.contains("'table'"):
			found_table = true
	check(found_table, "Removing the table object warns about the missing 'table', got %s" % [warnings2])
	check(town.households().is_empty(), "Neither house exports a household")
	discard(town)

func test_bad_beds_and_unique_assignment() -> void:
	var town := make_town()
	var house := make_house(town, "BedHouse")
	house.residents.append(make_spec("yui", "Yui", "", 0, "garden", 30, 30))
	house.residents.append(make_spec("taro", "Taro", "pot", 0, "garden", 30, 30))
	house.residents.append(make_spec("sora", "Sora", "bed_9", 0, "garden", 30, 30))
	house.residents.append(make_spec("mika", "Mika", "bed", 0, "garden", 30, 30))
	house.residents.append(make_spec("kenta", "Kenta", "bed", 0, "garden", 30, 30))
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings_contain(warnings, "needs a Bed ID"), "Blank Bed ID warns, got %s" % [warnings])
	check(warnings_contain(warnings, "Bed ID 'pot'") and warnings_contain(warnings, "not a bed or futon"), "Non-bed object warns, got %s" % [warnings])
	check(warnings_contain(warnings, "Bed ID 'bed_9'"), "Unknown bed ID warns, got %s" % [warnings])
	check(warnings_contain(warnings, "Bed 'bed'") and warnings_contain(warnings, "already assigned"), "Shared bed warns, got %s" % [warnings])
	check(household_ids(town) == ["mika"], "Only the first resident with a valid unique bed exports, got %s" % [household_ids(town)])
	check(not town.paint_warnings().is_empty() and warnings_contain(town.paint_warnings(), "Bed"), "Left-out residents block export")
	# Adding a second bed lets the fifth resident live there too.
	var added: Node2D = house.add_furniture("bed", Vector2i(2, 2))
	check(added != null and added.name == &"bed_2", "Second bed gets the stable ID bed_2")
	house.residents[4].set("bed_id", "bed_2")
	house.residents.remove_at(0)
	house.residents.remove_at(0)
	house.residents.remove_at(0)
	check(household_ids(town) == ["mika", "kenta"], "Two residents use bed and bed_2, got %s" % [household_ids(town)])
	check(town.household_warnings().is_empty(), "Unique beds and IDs clear household warnings, got %s" % [town.household_warnings()])
	check(town.paint_warnings().is_empty(), "Valid household unblocks paint_warnings, got %s" % [town.paint_warnings()])
	discard(town)

func household_ids(town: Node) -> Array:
	var out := []
	for entry in town.households():
		for resident in entry["residents"]:
			out.append(resident["id"])
	return out

func test_duplicate_and_reserved_ids() -> void:
	var town := make_town()
	var house := make_house(town, "DupHouse")
	house.residents.append(make_spec("yui", "Yui", "bed", 0, "garden", 30, 30))
	house.residents.append(make_spec("yui", "Yui Two", "futon", 0, "garden", 30, 30))
	check(household_ids(town) == ["yui", "yui_2"], "Duplicate authored ID is suffixed deterministically, got %s" % [household_ids(town)])
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings_contain(warnings, "already used in this town") and warnings_contain(warnings, "'yui_2'"), "Duplicate resident ID warns with the exported ID, got %s" % [warnings])
	check(town.paint_warnings().is_empty(), "Suffixed duplicate ID is advisory, not a blocker")
	# Reserved built-in IDs are never handed to authored residents.
	house.residents[1].set("resident_id", "hana")
	check(household_ids(town) == ["yui", "hana_2"], "Built-in resident ID is suffixed, got %s" % [household_ids(town)])
	check(warnings_contain(town.household_warnings(), "belongs to a built-in resident"), "Reserved resident ID warns, got %s" % [town.household_warnings()])
	# Bad IDs and blank names are left out.
	house.residents[1].set("resident_id", "Hana")
	check(warnings_contain(town.household_warnings(), "needs a Resident ID"), "Uppercase ID is rejected with guidance")
	house.residents[1].set("resident_id", "hana2")
	house.residents[1].set("display_name", "   ")
	check(warnings_contain(town.household_warnings(), "needs a Display Name"), "Blank display name warns")
	check(household_ids(town) == ["yui"], "Invalid residents are left out")
	check(town.paint_warnings().size() == 1, "Left-out resident blocks export")
	# Null slots are reported, not crashed on.
	house.residents[1].set("resident_id", "taro")
	house.residents[1].set("display_name", "Taro")
	house.residents.append(null)
	check(warnings_contain(town.household_warnings(), "slot 3") and warnings_contain(town.household_warnings(), "empty"), "Empty resident slot warns, got %s" % [town.household_warnings()])
	check(household_ids(town) == ["yui", "taro"], "Valid residents around an empty slot still export")
	discard(town)

func test_defaults_and_advisory_clamps() -> void:
	var fresh: Resource = (load(RESIDENT_SCRIPT) as Script).new()
	check(fresh.get("resident_id") == "" and fresh.get("display_name") == "" and fresh.get("bed_id") == "", "New Resident Spec starts with empty identity and bed fields")
	check(fresh.get("appearance") == 0 and fresh.get("interest") == "garden", "New Resident Spec defaults appearance 0 and interest garden")
	check(fresh.get("hunger") == 30 and fresh.get("thirst") == 35, "New Resident Spec defaults hunger 30 and thirst 35, got %s/%s" % [fresh.get("hunger"), fresh.get("thirst")])
	check(bool(fresh.get("resource_local_to_scene")), "New Resident Spec is local to scene")

	var town := make_town()
	var house := make_house(town, "ClampHouse")
	house.set("starting_food", 99)
	house.residents.append(make_spec("yui", "Yui", "bed", 99, "mountain", -20, 250))
	var entries: Array = town.households()
	check(entries.size() == 1, "Clamped household still exports")
	var entry: Dictionary = entries[0]
	var resident: Dictionary = entry["residents"][0]
	check(entry["food"] == 36, "Food clamps to 36, got %s" % [entry["food"]])
	check(resident["appearance"] == 10 and resident["hunger"] == 0 and resident["thirst"] == 100, "Needs clamp to contract ranges, got %s" % [resident])
	check(resident["interest"] == "garden", "Unknown interest falls back to garden, got %s" % [resident["interest"]])
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings_contain(warnings, "outside 0..36") and warnings_contain(warnings, "outside 0..10"), "Food and appearance clamps warn, got %s" % [warnings])
	check(warnings_contain(warnings, "Hunger -20") and warnings_contain(warnings, "Thirst 250"), "Need clamps warn, got %s" % [warnings])
	check(warnings_contain(warnings, "Interest 'mountain'") and warnings_contain(warnings, "Choose 'garden' or 'shore'"), "Unknown interest warns with both choices, got %s" % [warnings])
	check(town.paint_warnings().is_empty(), "Clamped values are advisory, not blockers")
	house.set("starting_food", -4)
	check(town.households()[0]["food"] == 0, "Negative food clamps to 0")
	check(warnings_contain(town.household_warnings(), "outside 0..36"), "Negative food warns")
	discard(town)

func test_duplicate_household_room_id_left_out() -> void:
	var town := make_town()
	for index in 2:
		var house := make_house(town, "SharedHouse%d" % index)
		house.set("room_id", "shared_house")
		house.residents.append(make_spec("yui", "Yui", "bed", 0, "garden", 30, 30))
	var entries: Array = town.households()
	check(entries.size() == 1 and entries[0]["roomId"] == "shared_house", "Only the first household owns a duplicated room ID, got %s" % [entries])
	check(warnings_contain(town.household_warnings(), "already owns that room ID"), "Duplicate household room ID warns, got %s" % [town.household_warnings()])
	check(town.paint_warnings().size() == 1, "Duplicate household room ID blocks export")
	discard(town)

func test_ownership_after_duplication() -> void:
	var town := make_town()
	root.add_child(town)
	var house := make_house(town, "SeasideHouse", Vector2i(46, 12))
	house.set("starting_food", 12)
	house.residents.append(make_spec("yui", "Yui", "bed", 2, "garden", 35, 40))
	house.residents.append(make_spec("taro", "Taro", "futon", 6, "shore", 22, 18))
	var copy := house.duplicate() as Node2D
	copy.name = "SeasideHouse2"
	copy.position = Vector2(46 * 32, 20 * 32)
	town.add_child(copy)
	check(copy.resolved_room_id() == "seaside_house_2", "Duplicated cottage gets its own automatic room ID, got %s" % copy.resolved_room_id())
	check(copy.residents[0] != house.residents[0] and copy.residents[1] != house.residents[1], "Duplicated cottage owns independent Resident Specs")
	check(bool(copy.residents[0].get("resource_local_to_scene")), "Copied Resident Spec stays local to scene")
	var snapshot: Dictionary = town.snapshot()
	var entries: Array = snapshot["households"]
	check(entries.size() == 2 and entries[0]["roomId"] == "seaside_house" and entries[1]["roomId"] == "seaside_house_2", "Each cottage owns its own household entry, got %s" % [entries])
	check(entries[1]["residents"][0]["id"] == "yui_2" and entries[1]["residents"][1]["id"] == "taro_2", "Copied resident IDs are suffixed uniquely, got %s" % [entries[1]["residents"]])
	check(warnings_contain(town.household_warnings(), "already used in this town"), "Duplicated resident IDs warn before renaming, got %s" % [town.household_warnings()])
	check(town.paint_warnings().is_empty(), "Suffixed duplicate resident IDs stay advisory")
	# Editing the copy must not touch the original household.
	copy.residents[0].set("display_name", "Yui Copy")
	copy.residents[0].set("resident_id", "yui_2")
	copy.residents[1].set("resident_id", "taro_2")
	check(house.residents[0].get("display_name") == "Yui" and house.residents[1].get("resident_id") == "taro", "Original household is unchanged by edits to the copy")
	entries = town.snapshot()["households"]
	check(entries[0]["residents"][0]["name"] == "Yui" and entries[0]["residents"][0]["id"] == "yui", "Original household keeps its name and ID")
	check(entries[1]["residents"][0]["name"] == "Yui Copy" and entries[1]["residents"][0]["id"] == "yui_2", "Copy household owns its edited resident, got %s" % [entries[1]["residents"][0]])
	check(entries[1]["residents"][1]["id"] == "taro_2", "Copy household owns its second resident")
	check(town.household_warnings().is_empty(), "Renaming copied residents clears warnings, got %s" % [town.household_warnings()])
	check(house._editor_warnings().is_empty() and copy._editor_warnings().is_empty(), "Both households are warning-free after renaming, got %s / %s" % [house._editor_warnings(), copy._editor_warnings()])

	# PackedScene instancing (the save/reload and editor copy path) localizes specs too.
	var packed := PackedScene.new()
	check(packed.pack(house) == OK, "Household cottage packs into a PackedScene")
	var temp_path := "user://authoring_probe_%d.tscn" % OS.get_process_id()
	check(ResourceSaver.save(packed, temp_path) == OK, "Packed household scene saves for reload")
	var loaded := ResourceLoader.load(temp_path, "", ResourceLoader.CACHE_MODE_IGNORE) as PackedScene
	check(loaded != null, "Packed household scene reloads")
	if loaded != null:
		var first := loaded.instantiate() as Node2D
		var second := loaded.instantiate() as Node2D
		check(first.residents.size() == 2 and first.residents[0] != second.residents[0], "Two instances of a saved household get independent residents")
		first.residents[0].set("display_name", "Changed First")
		check(second.residents[0].get("display_name") == "Yui", "Editing one instance does not touch the other")
		discard(first)
		discard(second)
	DirAccess.remove_absolute(ProjectSettings.globalize_path(temp_path))
	discard(town)

func test_facade_controls_and_inspector_visibility() -> void:
	var town := make_town()
	var cottage := (load(COTTAGE_SCENE) as PackedScene).instantiate() as Node2D
	cottage.name = "FacadeHouse"
	town.add_child(cottage)
	check(cottage.get("use_facade_kit") == false, "use_facade_kit defaults to false")
	check(cottage.get("roof_style") == 0 and cottage.get("front_style") == 0, "roof_style and front_style default to 0")
	var meta := {}
	for property in cottage.get_property_list():
		meta[String(property.name)] = property
	for style_name in ["roof_style", "front_style"]:
		var property: Dictionary = meta.get(style_name, {})
		check(int(property.get("type", -1)) == TYPE_INT, "%s is an int property" % style_name)
		check(int(property.get("hint", -1)) == PROPERTY_HINT_ENUM, "%s uses an enum hint" % style_name)
		var choices := String(property.get("hint_string", "")).split(",")
		check(choices.size() == 3, "%s offers exactly three choices, got %s" % [style_name, choices])
		for choice in choices:
			check(not choice.is_empty() and not choice.contains("provisional"), "%s has a named finish" % style_name)
	check(int(meta.get("use_facade_kit", {}).get("type", -1)) == TYPE_BOOL, "use_facade_kit is a bool property")
	check(String(meta.roof_style.hint_string) == "Harbour Slate,Rust Clay,Verdigris Tile" and
		String(meta.front_style.hint_string) == "Cream Plaster,Cedar Weatherboard,White Plaster & Dark Timber",
		"Roof and front labels match the artwork in order")

	# Values clamp into the three choices.
	cottage.set("roof_style", 9)
	check(cottage.get("roof_style") == 2, "roof_style clamps high to 2")
	cottage.set("roof_style", -3)
	check(cottage.get("roof_style") == 0, "roof_style clamps low to 0")
	cottage.set("front_style", 7)
	check(cottage.get("front_style") == 2, "front_style clamps high to 2")
	cottage.set("front_style", -1)
	check(cottage.get("front_style") == 0, "front_style clamps low to 0")

	# Changing any control changes the refresh signature (which drives _refresh_editor).
	var signature: String = cottage.call("_signature")
	cottage.set("use_facade_kit", true)
	var kit_signature: String = cottage.call("_signature")
	check(kit_signature != signature, "Flipping use_facade_kit refreshes the cottage")
	cottage.set("roof_style", 1)
	var roof_signature: String = cottage.call("_signature")
	check(roof_signature != kit_signature, "Changing roof_style refreshes the cottage")
	cottage.set("front_style", 2)
	var front_signature: String = cottage.call("_signature")
	check(front_signature != roof_signature, "Changing front_style refreshes the cottage")
	# The kit draws nine baked roof/front textures and leaves Roof/Facade Art stored.
	check(cottage.facade() == "cottage" and cottage.facade_texture().resource_path.begins_with("res://assets/original/locales/facade_kit_"), "Kit on draws a facade kit texture, got %s" % cottage.facade_texture().resource_path)
	var combinations := {}
	for roof_index in 3:
		for front_index in 3:
			cottage.set("roof_style", roof_index)
			cottage.set("front_style", front_index)
			var texture: Texture2D = cottage.facade_texture()
			check(texture != null and texture.get_size() == Vector2(176, 160), "Kit facade fits the 176 x 160 shell at %d/%d" % [roof_index, front_index])
			check(texture.resource_path == "res://assets/original/locales/facade_kit_%d_%d.png" % [roof_index, front_index], "Kit picks roof %d front %d, got %s" % [roof_index, front_index, texture.resource_path])
			combinations[texture.resource_path] = true
	check(combinations.size() == 9, "Every roof and front combination has its own texture, got %d" % combinations.size())
	cottage.set("roof_style", 1)
	cottage.set("front_style", 2)
	cottage.set("use_facade_kit", false)
	check(cottage.facade() == "cottage" and cottage.facade_texture().resource_path == "res://assets/original/locales/cottage_harbour.png", "Turning the kit off restores the harbour facade")
	cottage.set("roof", 1)
	check(cottage.facade() == "neighbour" and cottage.facade_texture().resource_path == "res://assets/original/locales/cottage_cedar.png", "Roof choice controls the standard facade while the kit is off")
	var custom_art := load("res://assets/original/locales/cottage_plaster.png") as Texture2D
	cottage.set("facade_art", custom_art)
	check(cottage.facade_texture() == custom_art, "Facade Art still overrides the standard roof when the kit is off")
	cottage.set("use_facade_kit", true)
	check(cottage.facade_texture() != custom_art and cottage.facade_texture() != null, "Kit overrides Facade Art while on")
	cottage.set("use_facade_kit", false)
	check(cottage.facade_texture() == custom_art and cottage.get("facade_art") == custom_art, "Turning the kit off restores stored Facade Art")

	# Household edits also refresh.
	var food_before: String = cottage.call("_signature")
	cottage.set("starting_food", 7)
	check(cottage.call("_signature") != food_before, "Changing starting_food refreshes the cottage")
	var spec := make_spec("yui", "Yui", "bed", 1, "garden", 30, 30)
	cottage.residents.append(spec)
	var resident_before: String = cottage.call("_signature")
	spec.set("hunger", 55)
	spec.set("bed_id", "futon")
	check(cottage.call("_signature") != resident_before, "Editing a Resident Spec refreshes the cottage")

	# Root-only visibility: root shows the new controls, furniture items hide them.
	var root_visible := {}
	for property in cottage.get_property_list():
		root_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	for property_name in ["use_facade_kit", "roof_style", "front_style", "starting_food", "residents"]:
		check(root_visible.get(property_name, false), "Root Inspector exposes %s" % property_name)
	check(not root_visible.get("furniture_type", true), "Root Inspector still hides item fields")
	var item := cottage.add_furniture("bed", Vector2i(0, 0)) as Node2D
	var item_visible := {}
	for property in item.get_property_list():
		item_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	for property_name in ["use_facade_kit", "roof_style", "front_style", "starting_food", "residents"]:
		check(not item_visible.get(property_name, true), "Furniture Inspector hides %s" % property_name)
	check(item_visible.get("furniture_type", false), "Furniture Inspector still exposes furniture_type")
	var preset_root := (load(HOUSE_PRESET) as PackedScene).instantiate() as Node2D
	var preset_child := preset_root.get_node("bed") as Node2D
	var preset_visible := {}
	for property in preset_child.get_property_list():
		preset_visible[String(property.name)] = (int(property.usage) & PROPERTY_USAGE_EDITOR) != 0
	check(not preset_visible.get("residents", true) and not preset_visible.get("roof_style", true) and not preset_visible.get("use_facade_kit", true) and not preset_visible.get("starting_food", true), "Preset furniture child hides household and facade controls")
	check(preset_visible.get("furniture_type", false), "Preset furniture child keeps furniture_type")
	discard(preset_root)
	discard(town)

func run() -> void:
	test_blank_town_unchanged()
	test_new_household_with_preset()
	test_core_homes_ignore_household_fields()
	test_missing_table_and_sink()
	test_bad_beds_and_unique_assignment()
	test_duplicate_and_reserved_ids()
	test_defaults_and_advisory_clamps()
	test_duplicate_household_room_id_left_out()
	test_ownership_after_duplication()
	test_facade_controls_and_inspector_visibility()
	if not failed:
		print("Engawa authoring passed")
	quit(1 if failed else 0)
