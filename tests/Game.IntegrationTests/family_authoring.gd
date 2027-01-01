extends SceneTree
## Standalone headless probe for M5.4 scene authoring: FamilyTie, Town.family_ties,
## Town.population_seed, optional ResidentSpec fields and their snapshot shape,
## validation warnings/blockers and undo-safe duplication behaviour.
## Run from the repository root against an isolated copy of the project:
##   godot --headless --path <copy>/src/Game --script <copy>/tests/Game.IntegrationTests/family_authoring.gd

const TOWN_SCRIPT := "res://world/town.gd"
const COTTAGE_SCRIPT := "res://world/cottage.gd"
const HOUSE_PRESET := "res://world/presets/seaside_house.tscn"
const RESIDENT_SCRIPT := "res://world/resident_spec.gd"
const TIE_SCRIPT := "res://world/family_tie.gd"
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

func warnings_contain(warnings: PackedStringArray, fragment: String) -> bool:
	for warning in warnings:
		if warning.contains(fragment):
			return true
	return false

func make_house(town: Node, node_name: String, room_id := "", cell := Vector2i(2, 14)) -> Node2D:
	var house := (load(HOUSE_PRESET) as PackedScene).instantiate() as Node2D
	house.name = node_name
	if not room_id.is_empty():
		house.set("room_id", room_id)
	house.position = Vector2(cell * 32)
	town.add_child(house)
	return house

func make_clean_town(include_third := true) -> Node2D:
	var town := (load(TOWN_SCRIPT) as Script).new() as Node2D
	town.name = "Town"
	var ground := TileMapLayer.new()
	ground.name = "Ground"
	town.add_child(ground)
	var garden := TileMapLayer.new()
	garden.name = "Garden"
	town.add_child(garden)
	root.add_child(town)
	make_house(town, "PlayerCottage", "engawa_cottage_kitchen", Vector2i(2, 2))
	make_house(town, "FamilyCottage", "next_door", Vector2i(16, 2))
	if include_third:
		make_house(town, "ThirdCottage", "third_cottage", Vector2i(30, 2))
	return town

func make_spec(id: String, display: String, bed: String, options: Dictionary = {}) -> Resource:
	var spec: Resource = (load(RESIDENT_SCRIPT) as Script).new()
	spec.set("resident_id", id)
	spec.set("display_name", display)
	spec.set("bed_id", bed)
	for key in options.keys():
		spec.set(String(key), options[key])
	return spec

func make_tie(from_id: String, kind: String, to_id: String) -> Resource:
	var tie: Resource = (load(TIE_SCRIPT) as Script).new()
	tie.set("from_id", from_id)
	tie.set("kind", kind)
	tie.set("to_id", to_id)
	return tie

func add_ties(town: Node, triples: Array) -> void:
	town.family_ties.clear()
	for raw in triples:
		var triple: Array = raw
		town.family_ties.append(make_tie(String(triple[0]), String(triple[1]), String(triple[2])))

func resident_by_id(town: Node, id: String) -> Dictionary:
	var snapshot: Dictionary = town.snapshot()
	for entry in snapshot.get("households", []):
		for resident in entry["residents"]:
			if resident["id"] == id:
				return resident
	return {}

# --- Tests ------------------------------------------------------------------

func test_resources_and_unchanged_stock() -> void:
	var tie: Resource = (load(TIE_SCRIPT) as Script).new()
	check(tie.get("from_id") == "" and tie.get("to_id") == "" and tie.get("kind") == "parent", "New FamilyTie defaults to empty IDs and parent")
	check(bool(tie.get("resource_local_to_scene")), "New FamilyTie is local to scene")
	check(load(TIE_SCRIPT).KINDS == ["parent", "grandparent", "sibling", "partner", "caregiver"], "FamilyTie offers the five documented kinds")
	check(load(TIE_SCRIPT).is_valid_kind("grandparent") and not load(TIE_SCRIPT).is_valid_kind("cousin"), "FamilyTie validates kinds")
	var tie_meta := {}
	for property in tie.get_property_list():
		tie_meta[String(property.name)] = property
	check(int(tie_meta.get("kind", {}).get("hint", -1)) == PROPERTY_HINT_ENUM, "FamilyTie.kind uses an enum hint")
	check(String(tie_meta["kind"]["hint_string"]) == "parent,grandparent,sibling,partner,caregiver", "FamilyTie.kind enum lists the five kinds")

	var fresh: Resource = (load(RESIDENT_SCRIPT) as Script).new()
	check(fresh.get("life_stage") == "adult" and int(fresh.get("age")) == 0, "New ResidentSpec defaults to adult with age 0 unset")
	check(fresh.get("occupation") == "" and fresh.get("vary_leisure") == false and fresh.get("vary_needs") == false, "New ResidentSpec defaults occupation empty and variation off")
	var spec_meta := {}
	for property in fresh.get_property_list():
		spec_meta[String(property.name)] = property
	check(int(spec_meta.get("life_stage", {}).get("hint", -1)) == PROPERTY_HINT_ENUM, "ResidentSpec.life_stage uses an enum hint")
	check(String(spec_meta["life_stage"]["hint_string"]) == "child,teen,adult,elder", "ResidentSpec.life_stage offers child, teen, adult, elder")

	var town := make_clean_town()
	check(town.family_ties.is_empty() and int(town.population_seed) == 0, "Clean town defaults to no ties and seed 0")
	var snapshot: Dictionary = town.snapshot()
	var keys: Array = snapshot.keys()
	keys.sort()
	check(keys == ["beach", "cottages", "ground", "interiors", "props", "spawn"], "Clean town snapshot keeps its original keys, got %s" % [keys])
	check(not snapshot.has("familyTies") and not snapshot.has("populationSeed") and not snapshot.has("households"), "Unused family, seed and household keys stay omitted")
	check(town.household_warnings().is_empty() and town.family_warnings().is_empty(), "Clean town has no family warnings, got %s" % [town.household_warnings()])
	check(town.paint_warnings().is_empty(), "Clean town has no blockers")
	var town_meta := {}
	for property in town.get_property_list():
		town_meta[String(property.name)] = property
	check(town_meta.has("family_ties") and town_meta.has("population_seed"), "Town exports family_ties and population_seed")
	check(int(town_meta["family_ties"].get("type", -1)) == TYPE_ARRAY, "Town.family_ties is an exported array")

	# A default authored resident exports exactly the pre-5.4 fields.
	var house := make_house(town, "HillHouse")
	house.residents.append(make_spec("yui", "Yui", "bed", {"age": 30}))
	var resident := resident_by_id(town, "yui")
	var resident_keys: Array = resident.keys()
	resident_keys.sort()
	check(resident_keys == ["age", "appearance", "bedId", "hunger", "id", "interest", "name", "thirst"], "Only age is added when other optional fields are default, got %s" % [resident_keys])
	check(not town.snapshot().has("familyTies"), "Household without ties adds no familyTies key")
	house.residents[0].set("age", 0)
	resident = resident_by_id(town, "yui")
	var default_keys: Array = resident.keys()
	default_keys.sort()
	check(default_keys == ["appearance", "bedId", "hunger", "id", "interest", "name", "thirst"], "Unchanged resident snapshot keys stay byte-for-byte familiar, got %s" % [default_keys])
	discard(town)

func test_optional_resident_fields_in_snapshot() -> void:
	var town := make_clean_town()
	var house := make_house(town, "HillHouse")
	house.residents.append(make_spec("yui", "Yui", "bed", {"age": 44, "occupation": "  Baker  ", "vary_needs": true}))
	house.residents.append(make_spec("kenta", "Kenta", "futon", {
		"life_stage": "child", "age": 10, "occupation": "Student", "vary_leisure": true, "vary_needs": true,
	}))
	add_ties(town, [["yui", "caregiver", "kenta"]])
	var snapshot: Dictionary = town.snapshot()
	check(snapshot.get("familyTies", []) == [{"fromId": "yui", "kind": "caregiver", "toId": "kenta"}], "Valid tie exports in camelCase, got %s" % [snapshot.get("familyTies", [])])
	var household: Dictionary = snapshot["households"][0]
	var yui: Dictionary = household["residents"][0]
	var kenta: Dictionary = household["residents"][1]
	check(yui.get("age") == 44 and yui.get("occupation") == "Baker" and yui.get("varyNeeds") == true, "Adult exports age, trimmed occupation and varyNeeds, got %s" % [yui])
	check(not yui.has("lifeStage") and not yui.has("varyLeisure"), "Adult lifeStage and false varyLeisure are omitted, got %s" % [yui])
	check(kenta.get("lifeStage") == "child" and kenta.get("age") == 10 and kenta.get("occupation") == "Student" and kenta.get("varyLeisure") == true and kenta.get("varyNeeds") == true, "Child exports all opted-in fields, got %s" % [kenta])
	check(typeof(kenta["lifeStage"]) == TYPE_STRING and typeof(kenta["varyLeisure"]) == TYPE_BOOL and typeof(kenta["age"]) == TYPE_INT, "Optional snapshot fields use the contract types")
	check(town.household_warnings().is_empty() and town.paint_warnings().is_empty(), "Valid optional fields and tie are warning-free, got %s" % [town.household_warnings()])
	discard(town)

func test_invalid_optional_fields_are_advisory() -> void:
	var town := make_clean_town()
	var house := make_house(town, "HillHouse")
	var spec := make_spec("yui", "Yui", "bed", {"life_stage": "baby", "age": 3, "occupation": "   "})
	house.residents.append(spec)
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings_contain(warnings, "Life Stage 'baby'") and warnings_contain(warnings, "Choose child, teen, adult or elder"), "Unknown life stage warns with choices, got %s" % [warnings])
	check(warnings_contain(warnings, "Age 3") and warnings_contain(warnings, "must be 0 (unset) or 5..120"), "Age 3 warns with the 0 or 5..120 rule, got %s" % [warnings])
	check(warnings_contain(house._editor_warnings(), "Life Stage 'baby'"), "Cottage editor warning surfaces optional field issues")
	var resident := resident_by_id(town, "yui")
	check(not resident.has("lifeStage") and not resident.has("age") and not resident.has("occupation") and not resident.has("varyLeisure") and not resident.has("varyNeeds"), "Invalid optional values fall back to defaults and stay omitted, got %s" % [resident])
	check(town.paint_warnings().is_empty(), "Optional field fallbacks stay advisory, not blockers")
	for bad_age in [-7, 130]:
		spec.set("age", bad_age)
		check(warnings_contain(town.household_warnings(), "Age %d" % bad_age), "Out-of-range age %d warns" % bad_age)
		check(not resident_by_id(town, "yui").has("age"), "Out-of-range age %d normalizes to unset" % bad_age)
	for good_age in [5, 120]:
		spec.set("age", good_age)
		check(resident_by_id(town, "yui").get("age") == good_age, "Age %d is accepted and exported" % good_age)
	check(not warnings_contain(town.household_warnings(), "Age 5") and not warnings_contain(town.household_warnings(), "Age 120"), "Accepted boundary ages do not warn")
	spec.set("age", 0)
	spec.set("life_stage", "elder")
	check(resident_by_id(town, "yui").get("lifeStage") == "elder", "Elder life stage exports")
	spec.set("life_stage", "teen")
	check(resident_by_id(town, "yui").get("lifeStage") == "teen", "Teen life stage exports")
	discard(town)

func test_population_seed_snapshot_and_range() -> void:
	var town := make_clean_town()
	for seed_value in [-42, 1, 2147483647, -2147483648]:
		town.population_seed = seed_value
		var snapshot: Dictionary = town.snapshot()
		check(snapshot.get("populationSeed") == seed_value and typeof(snapshot["populationSeed"]) == TYPE_INT, "Signed 32-bit seed %d exports exactly" % seed_value)
		check(town.family_warnings().is_empty() and town.paint_warnings().is_empty(), "Valid seed %d is warning-free" % seed_value)
	for raw_seed in [2147483648, -2147483649, 999999999999]:
		town.population_seed = raw_seed
		var expected := clampi(raw_seed, -2147483648, 2147483647)
		var snapshot: Dictionary = town.snapshot()
		check(snapshot.get("populationSeed") == expected, "Seed %d clamps to signed 32-bit %d, got %s" % [raw_seed, expected, snapshot.get("populationSeed")])
		check(warnings_contain(town.family_warnings(), "Population Seed %d" % raw_seed), "Out-of-range seed %d warns" % raw_seed)
		check(town.paint_warnings().is_empty(), "Seed clamp is advisory, not a blocker")
	town.population_seed = 0
	check(not town.snapshot().has("populationSeed"), "Seed 0 is omitted again")
	discard(town)

func test_valid_ties_and_snapshot() -> void:
	var town := make_clean_town()
	var hill := make_house(town, "HillHouse", "", Vector2i(2, 14))
	hill.residents.append(make_spec("yui", "Yui", "bed", {"age": 44, "occupation": "Baker"}))
	hill.residents.append(make_spec("kenta", "Kenta", "futon", {"life_stage": "child", "age": 10}))
	var river := make_house(town, "RiverHouse", "", Vector2i(16, 14))
	river.residents.append(make_spec("sora", "Sora", "bed", {"age": 42}))
	river.residents.append(make_spec("mika", "Mika", "futon", {"life_stage": "teen", "age": 15}))
	add_ties(town, [
		["neighbour", "parent", "yui"],
		["sachi", "grandparent", "kenta"],
		["yui", "parent", "kenta"],
		["yui", "caregiver", "kenta"],
		[" yui ", "partner", " sora "],
		["kenta", "sibling", "mika"],
		["sora", "parent", "mika"],
		["sora", "caregiver", "mika"],
		["yui", "grandparent", "mika"],
	])
	var snapshot: Dictionary = town.snapshot()
	var expected := [
		{"fromId": "neighbour", "kind": "parent", "toId": "yui"},
		{"fromId": "sachi", "kind": "grandparent", "toId": "kenta"},
		{"fromId": "yui", "kind": "parent", "toId": "kenta"},
		{"fromId": "yui", "kind": "caregiver", "toId": "kenta"},
		{"fromId": "yui", "kind": "partner", "toId": "sora"},
		{"fromId": "kenta", "kind": "sibling", "toId": "mika"},
		{"fromId": "sora", "kind": "parent", "toId": "mika"},
		{"fromId": "sora", "kind": "caregiver", "toId": "mika"},
		{"fromId": "yui", "kind": "grandparent", "toId": "mika"},
	]
	check(snapshot.get("familyTies") == expected, "Authored ties export normalized, in order, without built-in ties; got %s" % [snapshot.get("familyTies")])
	for tie in snapshot.get("familyTies", []):
		var keys: Array = tie.keys()
		keys.sort()
		check(keys == ["fromId", "kind", "toId"], "Each familyTie entry has only fromId, kind and toId, got %s" % [keys])
	check(town.family_warnings().is_empty(), "Cross-home and built-in links are valid, got %s" % [town.family_warnings()])
	check(town.household_warnings().is_empty(), "Valid ties leave household warnings empty, got %s" % [town.household_warnings()])
	check(town.paint_warnings().is_empty(), "Valid ties leave paint_warnings empty")
	check(not snapshot.has("populationSeed"), "Ties alone do not add a populationSeed")
	discard(town)

func test_ambiguous_and_unresolvable_endpoints() -> void:
	var copied := make_clean_town()
	var original := make_house(copied, "FirstHouse", "first_house", Vector2i(2, 14))
	var later := make_house(copied, "SecondHouse", "second_house", Vector2i(46, 12))
	original.residents.append(make_spec("yui", "Yui", "bed"))
	original.residents.append(make_spec("yui", "Copy", "futon"))
	later.residents.append(make_spec("yui_2", "A different person", "bed"))
	add_ties(copied, [["yui_2", "sibling", "hana"]])
	var exported: Dictionary = copied.snapshot()
	check(exported.households[1].residents[0].id == "yui_2" and exported.households[0].residents[1].id == "yui_3", "A later explicit ID wins over an automatic suffix")
	check(exported.get("familyTies", []).size() == 1, "A stable ID still resolves when an unrelated ID is duplicated")
	discard(copied)
	var town := make_clean_town()
	var hill := make_house(town, "HillHouse", "", Vector2i(2, 14))
	hill.residents.append(make_spec("yui", "Yui", "bed"))
	hill.residents.append(make_spec("kenta", "Kenta", "futon", {"life_stage": "child"}))
	var river := make_house(town, "RiverHouse", "", Vector2i(16, 14))
	river.residents.append(make_spec("yui", "Yui Two", "bed"))
	river.residents.append(make_spec("taro", "Taro", "futon"))
	var collision := make_house(town, "CollisionHouse", "", Vector2i(30, 14))
	collision.residents.append(make_spec("mio", "Not Mio", "bed"))
	collision.residents.append(make_spec("sora", "Sora", "futon"))
	var broken := make_house(town, "BrokenHouse", "", Vector2i(2, 20))
	broken.residents.append(make_spec("nori", "Nori", "missing_bed"))
	add_ties(town, [
		["yui", "parent", "kenta"],
		["yui_2", "parent", "kenta"],
		["mio", "parent", "kenta"],
		["nori", "parent", "kenta"],
		["ghost", "parent", "kenta"],
		["", "parent", "kenta"],
		["Yui", "parent", "kenta"],
		["traveller", "parent", "kenta"],
		["kenta", "parent", "kenta"],
		["taro", "partner", "sora"],
	])
	var warnings: PackedStringArray = town.household_warnings()
	var blockers: PackedStringArray = town.paint_warnings()
	check(warnings_contain(warnings, "ambiguous") and warnings_contain(warnings, "exported as yui, yui_2"), "Duplicated raw IDs make a link ambiguous and show suffixes, got %s" % [warnings])
	check(warnings_contain(warnings, "'yui_2' is an automatic export ID"), "A guessed export suffix is rejected explicitly, got %s" % [warnings])
	check(warnings_contain(warnings, "names built-in resident Mio") and warnings_contain(warnings, "ambiguous"), "An authored collision with a built-in ID is ambiguous, got %s" % [warnings])
	check(warnings_contain(warnings, "'nori' names an authored resident who is left out"), "A left-out resident endpoint is unresolvable, got %s" % [warnings])
	check(warnings_contain(warnings, "'ghost' does not match any resident"), "An unknown endpoint is rejected, got %s" % [warnings])
	check(warnings_contain(warnings, "From ID is empty"), "An empty endpoint is rejected, got %s" % [warnings])
	check(warnings_contain(warnings, "'Yui' is not a stable Resident ID"), "An invalid raw ID is rejected, got %s" % [warnings])
	check(warnings_contain(warnings, "'traveller' is the player, not a resident"), "The player is not a resident endpoint, got %s" % [warnings])
	check(warnings_contain(warnings, "'kenta' cannot be linked to themselves"), "Self-links are rejected, got %s" % [warnings])
	check(blockers.size() == 10, "Every invalid tie plus the broken source household is a blocker, got %d: %s" % [blockers.size(), blockers])
	var snapshot: Dictionary = town.snapshot()
	check(snapshot.get("familyTies") == [{"fromId": "taro", "kind": "partner", "toId": "sora"}], "Only the unambiguous tie reaches the snapshot, got %s" % [snapshot.get("familyTies")])
	# The left-out resident's household is already reported as a household blocker too.
	check(warnings_contain(warnings, "Bed ID 'missing_bed'"), "Broken source household keeps its own warning")
	discard(town)

func test_missing_third_cottage_and_malformed_ties() -> void:
	var town := make_clean_town(false)
	var hill := make_house(town, "HillHouse")
	hill.residents.append(make_spec("yui", "Yui", "bed"))
	hill.residents.append(make_spec("sora", "Sora", "futon"))
	add_ties(town, [
		["sachi", "grandparent", "yui"],
		["hana", "partner", "sora"],
		["neighbour", "parent", "yui"],
	])
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings_contain(warnings, "'sachi' names built-in resident Sachi") and warnings_contain(warnings, "third_cottage"), "Sachi is unavailable without third_cottage, got %s" % [warnings])
	check(warnings_contain(warnings, "'hana' names built-in resident Hana"), "Hana is unavailable without third_cottage, got %s" % [warnings])
	check(town.snapshot().get("familyTies") == [{"fromId": "neighbour", "kind": "parent", "toId": "yui"}], "Aki stays linkable without third_cottage, got %s" % [town.snapshot().get("familyTies")])

	add_ties(town, [["yui", "cousin", "sora"]])
	check(warnings_contain(town.household_warnings(), "unknown kind 'cousin'"), "Unknown tie kind is rejected, got %s" % [town.household_warnings()])
	check(not town.paint_warnings().is_empty(), "Unknown tie kind is a blocker")
	town.family_ties.clear()
	town.family_ties.append(null)
	check(warnings_contain(town.household_warnings(), "Family tie slot 1 is empty"), "An empty tie slot is reported")
	check(not town.paint_warnings().is_empty(), "An empty tie slot is a blocker")
	check(not town.snapshot().has("familyTies"), "No valid ties means no familyTies key")
	discard(town)

func test_builtin_duplicates_and_ancestry_rules() -> void:
	var town := make_clean_town()
	var hill := make_house(town, "HillHouse", "", Vector2i(2, 14))
	hill.residents.append(make_spec("yui", "Yui", "bed"))
	hill.residents.append(make_spec("taro", "Taro", "futon"))
	var river := make_house(town, "RiverHouse", "", Vector2i(16, 14))
	river.residents.append(make_spec("sora", "Sora", "bed"))
	river.residents.append(make_spec("mika", "Mika", "futon", {"life_stage": "child"}))

	# Built-in ties stay simulation-owned.
	add_ties(town, [["neighbour", "parent", "mio"], ["neighbour", "caregiver", "mio"], ["sachi", "grandparent", "hana"]])
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings_contain(warnings, "duplicates the built-in parent tie"), "Authoring Aki parent of Mio duplicates the built-in tie, got %s" % [warnings])
	check(warnings_contain(warnings, "duplicates the built-in caregiver tie"), "Authoring Aki caregiver for Mio duplicates the built-in tie, got %s" % [warnings])
	check(warnings_contain(warnings, "duplicates the built-in grandparent tie"), "Authoring Sachi grandparent of Hana duplicates the built-in tie, got %s" % [warnings])
	check(not town.snapshot().has("familyTies") and not town.paint_warnings().is_empty(), "Duplicating built-in ties never exports them or unblocks play")

	# Built-in facts participate in cycles and incompatible roles.
	add_ties(town, [["mio", "parent", "neighbour"]])
	check(warnings_contain(town.household_warnings(), "ancestry cycle"), "Mio parent of Aki cycles with the built-in tie, got %s" % [town.household_warnings()])
	add_ties(town, [["neighbour", "partner", "mio"]])
	check(warnings_contain(town.household_warnings(), "incompatible roles") and warnings_contain(town.household_warnings(), "cannot also be partners"), "Aki and Mio cannot also be partners, got %s" % [town.household_warnings()])
	add_ties(town, [["mio", "sibling", "neighbour"]])
	check(warnings_contain(town.household_warnings(), "cannot also be siblings"), "Mio and Aki cannot also be siblings, got %s" % [town.household_warnings()])

	# Duplicate facts, including reversed symmetric links.
	add_ties(town, [["yui", "parent", "taro"], ["yui", "parent", "taro"]])
	check(warnings_contain(town.household_warnings(), "duplicates an earlier parent tie"), "Directed duplicate is rejected")
	add_ties(town, [["yui", "sibling", "taro"], ["taro", "sibling", "yui"]])
	check(warnings_contain(town.household_warnings(), "duplicates an earlier sibling tie"), "Reversed sibling duplicate is rejected, got %s" % [town.household_warnings()])
	add_ties(town, [["yui", "partner", "taro"], ["taro", "partner", "yui"]])
	check(warnings_contain(town.household_warnings(), "duplicates an earlier partner tie"), "Reversed partner duplicate is rejected, got %s" % [town.household_warnings()])
	check(not town.paint_warnings().is_empty(), "Duplicates are blockers")

	# Ancestry cycles, including through a longer chain and a grandparent edge.
	add_ties(town, [["yui", "parent", "taro"], ["taro", "parent", "yui"]])
	check(warnings_contain(town.household_warnings(), "creates an ancestry cycle"), "Two-way parenthood is a cycle, got %s" % [town.household_warnings()])
	add_ties(town, [["yui", "parent", "taro"], ["taro", "parent", "sora"], ["sora", "parent", "yui"]])
	check(warnings_contain(town.household_warnings(), "creates an ancestry cycle"), "A three-person ancestry cycle is rejected, got %s" % [town.household_warnings()])
	add_ties(town, [["yui", "grandparent", "taro"], ["taro", "parent", "yui"]])
	check(warnings_contain(town.household_warnings(), "creates an ancestry cycle"), "Grandparent and reverse parent is a cycle, got %s" % [town.household_warnings()])

	# Incompatible roles on the same pair, in either authoring order.
	var cases := [
		[["yui", "parent", "taro"], ["yui", "grandparent", "taro"]],
		[["yui", "partner", "taro"], ["yui", "parent", "taro"]],
		[["yui", "parent", "taro"], ["yui", "partner", "taro"]],
		[["yui", "partner", "taro"], ["taro", "grandparent", "yui"]],
		[["yui", "partner", "hana"], ["yui", "parent", "sachi"]],
		[["yui", "partner", "taro"], ["yui", "sibling", "taro"]],
		[["yui", "sibling", "taro"], ["taro", "partner", "yui"]],
		[["yui", "parent", "taro"], ["yui", "sibling", "taro"]],
		[["yui", "sibling", "taro"], ["taro", "parent", "yui"]],
		[["yui", "parent", "sora"], ["sora", "parent", "taro"], ["yui", "partner", "taro"]],
	]
	for raw_case in cases:
		add_ties(town, raw_case)
		check(warnings_contain(town.household_warnings(), "incompatible roles"), "Incompatible roles rejected for %s, got %s" % [raw_case, town.household_warnings()])
		check(not town.paint_warnings().is_empty(), "Incompatible roles are blockers")

	# Compatible roles on the same pair are kept as separate facts.
	add_ties(town, [["yui", "parent", "mika"], ["yui", "caregiver", "mika"], ["sora", "parent", "mika"], ["sora", "caregiver", "mika"]])
	check(town.paint_warnings().is_empty(), "Parent and caregiver for the same child are compatible, got %s" % [town.paint_warnings()])
	var snapshot: Dictionary = town.snapshot()
	check(snapshot.get("familyTies", []).size() == 4, "Compatible roles on the same pair export as separate facts, got %s" % [snapshot.get("familyTies")])
	check(town.family_warnings().is_empty(), "Plausible compatible roles have no advisories, got %s" % [town.family_warnings()])
	discard(town)

func test_caregiver_stages_and_missing_caregiver_advisory() -> void:
	var town := make_clean_town()
	var hill := make_house(town, "HillHouse", "", Vector2i(2, 14))
	hill.residents.append(make_spec("yui", "Yui", "bed"))
	hill.residents.append(make_spec("kenta", "Kenta", "futon", {"life_stage": "child"}))
	var river := make_house(town, "RiverHouse", "", Vector2i(16, 14))
	river.residents.append(make_spec("taro", "Taro", "bed"))
	river.residents.append(make_spec("haru", "Haru", "futon", {"life_stage": "elder"}))

	# A child with no caregiver gets only an advisory.
	check(town.paint_warnings().is_empty(), "Missing caregiver does not block play")
	var warnings: PackedStringArray = town.family_warnings()
	check(warnings_contain(warnings, "Dependent 'Kenta' (kenta) in 'hill_house' has no caregiver in the same home"), "Missing caregiver advisory names the person and home, got %s" % [warnings])
	check(warnings_contain(warnings, "no adult is assigned automatically"), "Missing caregiver advisory says nobody is assigned silently")
	# Built-in Mio already has Aki as a local caregiver.
	check(not warnings_contain(warnings, "'Mio'"), "Built-in Mio does not get a false missing-caregiver advisory, got %s" % [warnings])
	var base_count := warnings.size()

	# Same-home adult caregiver clears the advisory; parent and caregiver are compatible.
	add_ties(town, [["yui", "parent", "kenta"], ["yui", "caregiver", "kenta"]])
	check(town.family_warnings().is_empty() and town.paint_warnings().is_empty(), "Same-home parent and caregiver clears advisories, got %s" % [town.family_warnings()])
	check(town.snapshot()["familyTies"].size() == 2, "Parent and caregiver for the same child both export")

	# A cross-home caregiver is valid and recognised, but still local-caregiver advisory only.
	add_ties(town, [["haru", "caregiver", "kenta"]])
	check(town.paint_warnings().is_empty(), "Elder cross-home caregiver is a valid link, got %s" % [town.paint_warnings()])
	warnings = town.family_warnings()
	check(warnings_contain(warnings, "no caregiver in the same home"), "Cross-home caregiver leaves the local advisory in place, got %s" % [warnings])
	check(warnings.size() == 1, "Cross-home elder caregiver adds no age or stage advisory, got %s" % [warnings])

	# A built-in adult can be a caregiver for an authored child too.
	add_ties(town, [["neighbour", "caregiver", "kenta"]])
	check(town.paint_warnings().is_empty(), "Built-in Aki as caregiver for a child is valid")
	check(town.snapshot()["familyTies"] == [{"fromId": "neighbour", "kind": "caregiver", "toId": "kenta"}], "Built-in caregiver tie exports once, got %s" % [town.snapshot()["familyTies"]])

	# Wrong stages are blockers.
	var blocked_cases := [
		[["kenta", "caregiver", "yui"], "child"],
		[["mio", "caregiver", "kenta"], "child"],
		[["yui", "caregiver", "taro"], "adult"],
		[["yui", "caregiver", "haru"], "elder"],
		[["kenta", "caregiver", "haru"], "child"],
	]
	for raw_case in blocked_cases:
		var triple: Array = raw_case[0]
		add_ties(town, [triple])
		warnings = town.household_warnings()
		check(warnings_contain(warnings, "adult or elder caregiver and a child or teen dependant"), "Caregiver stage rule rejects %s, got %s" % [triple, warnings])
		check(not town.paint_warnings().is_empty(), "Caregiver stage mismatch is a blocker for %s" % [triple])
		check(not town.snapshot().has("familyTies"), "Rejected caregiver link is not exported for %s" % [triple])

	# Sibling and caregiver are compatible for an adult sibling.
	add_ties(town, [["haru", "sibling", "kenta"], ["haru", "caregiver", "kenta"]])
	check(town.paint_warnings().is_empty(), "Sibling and caregiver can coexist, got %s" % [town.paint_warnings()])
	check(town.snapshot()["familyTies"].size() == 2, "Sibling and caregiver both export")
	discard(town)

func test_age_mismatch_advisories() -> void:
	var town := make_clean_town()
	var hill := make_house(town, "HillHouse", "", Vector2i(2, 14))
	hill.residents.append(make_spec("yui", "Yui", "bed", {"age": 20}))
	hill.residents.append(make_spec("kenta", "Kenta", "futon", {"life_stage": "child", "age": 10}))
	var river := make_house(town, "RiverHouse", "", Vector2i(16, 14))
	river.residents.append(make_spec("sora", "Sora", "bed", {"age": 42}))
	river.residents.append(make_spec("haru", "Haru", "futon", {"life_stage": "elder", "age": 70}))

	add_ties(town, [["yui", "parent", "kenta"], ["yui", "caregiver", "kenta"]])
	var warnings: PackedStringArray = town.family_warnings()
	check(warnings_contain(warnings, "implausibly aged: parent") and warnings_contain(warnings, "at least 12 years older"), "Close parent and child ages get an advisory, got %s" % [warnings])
	check(not warnings_contain(warnings, "unusual for life stage"), "Typical stage ages do not get the stage advisory, got %s" % [warnings])
	check(town.family_warnings().size() == 1, "A 10-year gap only triggers the parent age advisory, got %s" % [warnings])
	check(town.paint_warnings().is_empty(), "Age mismatches are advisory, never blockers")
	check(town.snapshot()["familyTies"].size() == 2, "Age mismatch still exports the authored ties")

	# Plausible ages and stages clear the advisories.
	hill.residents[0].set("age", 35)
	hill.residents[1].set("age", 12)
	check(town.family_warnings().is_empty(), "Parent 35 and child 12 are plausible, got %s" % [town.family_warnings()])

	# Grandparent gap: 23 years is flagged, 38 is plausible.
	river.residents[0].set("age", 35)
	add_ties(town, [["sora", "grandparent", "kenta"]])
	warnings = town.family_warnings()
	check(warnings_contain(warnings, "implausibly aged: grandparent") and warnings_contain(warnings, "at least 24 years older"), "Grandparent 35 and grandchild 12 get an advisory, got %s" % [warnings])
	river.residents[0].set("age", 50)
	check(not warnings_contain(town.family_warnings(), "implausibly aged"), "Grandparent 50 and grandchild 12 are plausible, got %s" % [town.family_warnings()])
	check(town.paint_warnings().is_empty(), "Grandparent age review never blocks")

	# Age unusual for the authored life stage is also advisory only.
	river.residents[1].set("age", 50)
	warnings = town.family_warnings()
	check(warnings_contain(warnings, "Review resident 'Haru' (haru): age 50 is unusual for life stage 'elder'"), "Elder age 50 gets a stage-age advisory, got %s" % [warnings])
	check(town.paint_warnings().is_empty(), "Stage-age mismatch is advisory, never a blocker")
	check(town.snapshot()["familyTies"].size() == 1, "Stage-age advisory still exports the valid tie")
	river.residents[1].set("life_stage", "adult")
	check(not warnings_contain(town.family_warnings(), "unusual for life stage"), "Adult age 50 is typical")
	hill.residents[1].set("age", 15)
	warnings = town.family_warnings()
	check(warnings_contain(warnings, "age 15 is unusual for life stage 'child'"), "Child age 15 gets a stage-age advisory, got %s" % [warnings])
	hill.residents[1].set("life_stage", "teen")
	check(not warnings_contain(town.family_warnings(), "unusual for life stage"), "Teen age 15 is typical")

	# Missing local caregiver for a teen also gets an advisory, not a guessed adult.
	var teen_house := make_house(town, "TeenHouse", "", Vector2i(30, 14))
	teen_house.residents.append(make_spec("mika", "Mika", "bed", {"life_stage": "teen", "age": 16}))
	warnings = town.family_warnings()
	check(warnings_contain(warnings, "Dependent 'Mika' (mika) in 'teen_house' has no caregiver in the same home"), "Teen without a caregiver gets an advisory, got %s" % [warnings])
	check(not warnings_contain(warnings, "unusual for life stage"), "Teen age 16 is plausible")
	check(town.paint_warnings().is_empty(), "Teen missing caregiver remains advisory")
	discard(town)

func test_duplicate_cottage_does_not_duplicate_ties() -> void:
	var town := make_clean_town()
	town.population_seed = 17
	var hill := make_house(town, "HillHouse", "", Vector2i(2, 14))
	hill.residents.append(make_spec("yui", "Yui", "bed", {"occupation": "Baker", "vary_leisure": true}))
	hill.residents.append(make_spec("kenta", "Kenta", "futon", {"life_stage": "child"}))
	add_ties(town, [["yui", "parent", "kenta"], ["yui", "caregiver", "kenta"]])
	var original_ties: Array = town.snapshot()["familyTies"]
	check(original_ties == [
		{"fromId": "yui", "kind": "parent", "toId": "kenta"},
		{"fromId": "yui", "kind": "caregiver", "toId": "kenta"},
	], "Original ties export before duplication, got %s" % [original_ties])
	check(town.family_ties.size() == 2, "Town owns two family tie resources")

	var copy := hill.duplicate() as Node2D
	copy.name = "HillHouseCopy"
	copy.position = Vector2(16 * 32, 14 * 32)
	town.add_child(copy)
	check(town.family_ties.size() == 2, "Duplicating a cottage does not duplicate Town ties")
	check(copy.residents[0] != hill.residents[0] and copy.residents[1] != hill.residents[1], "Copied cottage still localizes its own Resident Specs")
	var warnings: PackedStringArray = town.household_warnings()
	check(warnings_contain(warnings, "already used in this town"), "Copied raw resident IDs warn before renaming, got %s" % [warnings])
	check(warnings_contain(warnings, "ambiguous"), "Ties to duplicated raw IDs become ambiguous instead of binding suffixes, got %s" % [warnings])
	check(not town.paint_warnings().is_empty(), "Ambiguous copied IDs block export/play")
	check(not town.snapshot().has("familyTies"), "No tie is guessed or auto-suffixed for the copy, got %s" % [town.snapshot().get("familyTies")])

	# Explicit unique IDs on the copy restore the original ties without adding new ones.
	copy.residents[0].set("resident_id", "yui_copy")
	copy.residents[0].set("display_name", "Yui Copy")
	copy.residents[1].set("resident_id", "kenta_copy")
	copy.residents[1].set("display_name", "Kenta Copy")
	var snapshot: Dictionary = town.snapshot()
	check(snapshot.get("familyTies") == original_ties, "Ties still point only at the original residents, got %s" % [snapshot.get("familyTies")])
	check(snapshot.get("populationSeed") == 17, "Population seed survives duplication")
	check(snapshot["households"].size() == 2, "Both households export after explicit renames")
	var after_rename: PackedStringArray = town.family_warnings()
	check(town.paint_warnings().is_empty(), "Explicit unique copy IDs clear all blockers, got %s" % [town.paint_warnings()])
	check(after_rename.size() == 1 and warnings_contain(after_rename, "Dependent 'Kenta Copy' (kenta_copy) in 'hill_house_copy' has no caregiver in the same home"), "The copy's child keeps its own advisory and inherits no caregiver tie, got %s" % [after_rename])

	# Inline ties and seed survive saving/reloading a packed scene.
	town.family_ties[0].set("from_id", "yui")
	var packed := PackedScene.new()
	check(packed.pack(town) == OK, "Town with ties packs into a PackedScene")
	var temp_path := "user://family_authoring_probe_%d.tscn" % OS.get_process_id()
	check(ResourceSaver.save(packed, temp_path) == OK, "Packed town with ties saves for reload")
	var loaded := ResourceLoader.load(temp_path, "", ResourceLoader.CACHE_MODE_IGNORE) as PackedScene
	check(loaded != null, "Packed town with ties reloads")
	if loaded != null:
		var restored := loaded.instantiate() as Node2D
		check(restored.family_ties.size() == 2 and int(restored.population_seed) == 17, "Family ties and population seed survive reload")
		if restored.family_ties.size() == 2:
			check(restored.family_ties[0].get("from_id") == "yui" and restored.family_ties[0].get("kind") == "parent" and restored.family_ties[0].get("to_id") == "kenta", "First restored tie keeps its fields")
			check(restored.family_ties[1].get("kind") == "caregiver", "Second restored tie keeps its fields")
		discard(restored)
	DirAccess.remove_absolute(ProjectSettings.globalize_path(temp_path))
	discard(town)

func run() -> void:
	await process_frame
	test_resources_and_unchanged_stock()
	test_optional_resident_fields_in_snapshot()
	test_invalid_optional_fields_are_advisory()
	test_population_seed_snapshot_and_range()
	test_valid_ties_and_snapshot()
	test_ambiguous_and_unresolvable_endpoints()
	test_missing_third_cottage_and_malformed_ties()
	test_builtin_duplicates_and_ancestry_rules()
	test_caregiver_stages_and_missing_caregiver_advisory()
	test_age_mismatch_advisories()
	test_duplicate_cottage_does_not_duplicate_ties()
	if not failed:
		print("Engawa family authoring passed")
	quit(1 if failed else 0)
