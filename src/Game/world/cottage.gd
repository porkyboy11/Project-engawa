@tool
extends Node2D
## A 10 x 8 cottage: an 8 x 6 walkable room inside a one-cell shell.
##
## Editor use:
##   * Move a cottage natively; its position snaps to 32 px cells.
##   * Turn on Preview Interior, then add, select, drag and delete furniture
##     nodes with Godot's normal Scene tree and 2D tools.
##   * Children using this same script are furniture items. Their position is
##     relative to the cottage; floor cell (0, 0) is at (32, 32).
##   * Partitions are 1 x 1 wall cells. Place them edge to edge for solid
##     walls and leave floor cells empty between them for doorways.
##   * Extra cottages (any room ID other than the three built-in homes) can
##     hold a household: set Starting Food and add Resident Specs to Residents
##     in the Inspector. The room needs a "table", a "kitchen_sink" and a
##     different bed/futon object ID for every resident. Town.snapshot() then
##     exports "households"; see the Household group and warnings.
##
## Data contract (safe at runtime and during export):
##   site()   -> { roomId, origin: {x, y} }  in editor cells, plus entranceX,
##               purpose and displayName only when they differ from defaults
##   room()   -> { id, width, height, objects: [...] } matching rooms.json;
##               width and height are the outer footprint minus its one-cell shell
##   facade() -> "cottage" (blue roof) or "neighbour" (red roof)
##
## Nothing is drawn outside the editor. C# runtime drawing reads the data.

const CELL := 32
## Default floor dimensions for the unchanged 10 x 8 shell.
const ROOM_WIDTH := 8
const ROOM_HEIGHT := 6
const FOOTPRINT_SIZE := Vector2i(10, 8)
const FLOOR_ORIGIN := Vector2i(1, 1)
const ROOF_BLUE := 0
const ROOF_RED := 1
const DEFAULT_BUILDING_WIDTH := 10
const DEFAULT_BUILDING_DEPTH := 8
const DEFAULT_ENTRANCE_X := 4
const MIN_BUILDING_WIDTH := 6
const MAX_BUILDING_WIDTH := 24
const MIN_BUILDING_DEPTH := 6
const MAX_BUILDING_DEPTH := 20
const PURPOSES := ["residential", "supermarket", "restaurant", "bar", "church", "public", "storage"]

const KIND_ORDER := ["bed", "table", "kitchen_sink", "pot", "futon", "partition", "chair", "bench", "counter", "cupboard", "wardrobe", "fountain"]
const FURNITURE := {
	"bed": {"title": "Bed", "width": 2, "height": 3},
	"table": {"title": "Table", "width": 2, "height": 2},
	"kitchen_sink": {"title": "Kitchen sink", "width": 1, "height": 1},
	"pot": {"title": "Pot", "width": 1, "height": 1},
	"futon": {"title": "Futon", "width": 2, "height": 2},
	"partition": {"title": "Partition", "width": 1, "height": 1},
	"chair": {"title": "Chair", "width": 1, "height": 1},
	"bench": {"title": "Bench", "width": 2, "height": 1},
	"counter": {"title": "Counter", "width": 2, "height": 1},
	"cupboard": {"title": "Cupboard", "width": 1, "height": 1},
	"wardrobe": {"title": "Wardrobe", "width": 2, "height": 1},
	"fountain": {"title": "Fountain", "width": 1, "height": 1},
}
const PARTITION_KIND := "partition"
const FOUNTAIN_KIND := "fountain"
const AUTO_OFFSET := Vector2i(-1, -1)
const FACING_SOUTH := 0
const FACING_WEST := 1
const FACING_NORTH := 2
const FACING_EAST := 3
const FACING_NAMES := ["South", "West", "North", "East"]
const OBJECT_ART := preload("res://world/object_art.gd")
## The floor cell just inside the front door. Every reachable route starts here.
const ENTRANCE_CELL := Vector2i(3, 5)

## Exact starting layouts. Interaction offsets are relative to the furniture
## cell; (-1, -1) means automatic. next_door gains the futon without changing
## the four original objects or the 8 x 6 room size.
const ORIGINALS := {
	"engawa_cottage_kitchen": {
		"title": "Player",
		"roof": ROOF_BLUE,
		"objects": [
			{"kind": "kitchen_sink", "cell": Vector2i(5, 0), "offset": Vector2i(0, 1)},
			{"kind": "bed", "cell": Vector2i(0, 0), "offset": Vector2i(2, 1)},
			{"kind": "table", "cell": Vector2i(4, 3), "offset": Vector2i(-1, 0)},
			{"kind": "pot", "cell": Vector2i(7, 0), "offset": Vector2i(0, 1)},
		],
	},
	"next_door": {
		"title": "Neighbour",
		"roof": ROOF_RED,
		"objects": [
			{"kind": "bed", "cell": Vector2i(6, 0), "offset": Vector2i(-1, 1)},
			{"kind": "kitchen_sink", "cell": Vector2i(1, 0), "offset": Vector2i(0, 1)},
			{"kind": "pot", "cell": Vector2i(0, 4), "offset": Vector2i(1, 0)},
			{"kind": "table", "cell": Vector2i(1, 2), "offset": Vector2i(2, 0)},
			{"kind": "futon", "cell": Vector2i(4, 3), "offset": Vector2i(0, 2)},
		],
	},
}

const COTTAGE_TEXTURE := preload("res://assets/original/locales/cottage_harbour.png")
const NEIGHBOUR_TEXTURE := preload("res://assets/original/locales/cottage_cedar.png")
const FACADE_KIT := preload("res://world/facade_kit.gd")
const MODULAR_EXTERIOR := preload("res://world/modular_exterior.gd")
const MODULAR_INTERIOR := preload("res://world/modular_interior.gd")
const INSIDE_TEXTURE := preload("res://assets/original/seaside/inside.png")
const BED_TEXTURE := preload("res://assets/original/seaside/bed.png")
const TABLE_TEXTURE := preload("res://assets/original/seaside/table.png")
const SINK_TEXTURE := preload("res://assets/original/seaside/sink.png")
const POT_TEXTURE := preload("res://assets/original/seaside/pot.png")
const PARTITION_TEXTURE := preload("res://assets/original/seaside/partition.png")
const CHAIR_TEXTURE := preload("res://assets/original/seaside/chair.png")
const BENCH_TEXTURE := preload("res://assets/original/seaside/bench.png")
const COUNTER_TEXTURE := preload("res://assets/original/seaside/counter.png")
const CUPBOARD_TEXTURE := preload("res://assets/original/seaside/cupboard.png")
const WARDROBE_TEXTURE := preload("res://assets/original/seaside/wardrobe.png")
const FUTON_PATH := "res://assets/original/seaside/futon.png"

const ROOT_ONLY_PROPERTIES := [
	"roof", "facade_art", "room_id", "preview_interior",
	"building_width", "building_depth", "entrance_x", "building_name", "purpose",
	"floor_style", "wall_style", "window_columns", "solid_columns",
	"use_facade_kit", "roof_style", "front_style",
	"starting_food", "residents",
	"add_bed_button", "add_table_button", "add_sink_button", "add_pot_button", "add_futon_button",
	"add_partition_button",
	"add_chair_button", "add_bench_button", "add_counter_button", "add_cupboard_button", "add_wardrobe_button",
	"add_fountain_button",
	"load_player_button", "load_neighbour_button", "clear_furniture_button",
]
const ITEM_ONLY_PROPERTIES := ["furniture_type", "object_id", "facing", "object_label", "interaction_offset"]

# --- Root inspector ---------------------------------------------------------

@export_group("Cottage")
## Blue uses the harbour facade; red uses the cedar facade.
@export_enum("Blue (cottage)", "Red (neighbour)") var roof := ROOF_BLUE
## Alternate 176 × 160 facade with a door anchor at (80, 144).
@export var facade_art: Texture2D
## Leave empty to derive a snake_case ID from the node name. Set explicitly to
## keep an original room ID (or any ID agreed with the exported content).
@export_placeholder("Auto from node name")
var room_id := ""
## Editor-only cutaway. It is never drawn when the game runs.
@export var preview_interior := false

@export_group("Building")
## Outer footprint width in cells, including the one-cell wall shell (6..24).
@export_range(6, 24, 1) var building_width := DEFAULT_BUILDING_WIDTH:
	set(value):
		building_width = clampi(int(value), MIN_BUILDING_WIDTH, MAX_BUILDING_WIDTH)
		var max_entrance := maxi(1, building_width - 2)
		if int(entrance_x) > max_entrance:
			entrance_x = max_entrance
## Outer footprint depth in cells, including the one-cell wall shell (6..20).
@export_range(6, 20, 1) var building_depth := DEFAULT_BUILDING_DEPTH:
	set(value):
		building_depth = clampi(int(value), MIN_BUILDING_DEPTH, MAX_BUILDING_DEPTH)
## Outer column of the south entrance from the left, 1..width - 2.
@export_range(1, 22, 1) var entrance_x := DEFAULT_ENTRANCE_X:
	set(value):
		var max_entrance := maxi(1, int(building_width) - 2)
		entrance_x = clampi(int(value), 1, max_entrance)
## Optional display name exported with the site as displayName when nonempty.
@export var building_name := ""
## Town destination role. Residential sites omit purpose from site().
@export_enum("residential", "supermarket", "restaurant", "bar", "church", "public", "storage") var purpose := "residential"
## Floor finish for the modular interior: 0 Wood, 1 Tatami, 2 Dark Wood.
@export_enum("Wood", "Tatami", "Dark Wood") var floor_style := 0:
	set(value):
		floor_style = clampi(int(value), 0, 2)
## Wall finish for the modular interior: 0 Cedar, 1 Cream Plaster, 2 Shoji Paper.
@export_enum("Cedar", "Cream Plaster", "Shoji Paper") var wall_style := 0:
	set(value):
		wall_style = clampi(int(value), 0, 2)
## Extra window columns from the left, 1..width - 2. Invalid, duplicate and
## door columns are ignored with a warning; the door always wins.
@export var window_columns := PackedInt32Array()
## Solid wall columns that suppress windows, 1..width - 2. Invalid, duplicate
## and door columns are ignored with a warning; the door always wins.
@export var solid_columns := PackedInt32Array()

@export_group("Facade Kit")
## Nine baked roof/front finishes for the 10 x 8 shell. Off keeps Roof and
## Facade Art exactly as before; on draws the kit combination below and keeps
## Facade Art stored so switching it back off restores the previous facade.
@export var use_facade_kit := false
## Paired with Front Style, without changing the entrance or footprint.
@export_enum("Harbour Slate", "Rust Clay", "Verdigris Tile") var roof_style := 0:
	set(value):
		roof_style = clampi(value, 0, 2)
## Paired with Roof Style.
@export_enum("Cream Plaster", "Cedar Weatherboard", "White Plaster & Dark Timber") var front_style := 0:
	set(value):
		front_style = clampi(value, 0, 2)

@export_group("Household (extra cottages)")
## Starting pantry meals for this extra cottage's household, 0..36. Ignored on
## the three built-in homes and until at least one resident is added.
@export_range(0, 36, 1) var starting_food := 0
## Residents of this extra cottage. Add Resident Specs here in the Inspector.
## Each needs a unique stable Resident ID, a Display Name and its own Bed ID
## naming a bed or futon object in this room. This cottage also needs objects
## named "table" and "kitchen_sink". Specs are local to scene: copies get their
## own residents. Leave empty for an ordinary house with no household.
@export var residents: Array[ResidentSpec] = []

@export_group("Furniture tools")
@export_tool_button("Add Bed", "Add") var add_bed_button: Callable = _ui_add_bed
@export_tool_button("Add Table", "Add") var add_table_button: Callable = _ui_add_table
@export_tool_button("Add Kitchen Sink", "Add") var add_sink_button: Callable = _ui_add_sink
@export_tool_button("Add Pot", "Add") var add_pot_button: Callable = _ui_add_pot
@export_tool_button("Add Futon", "Add") var add_futon_button: Callable = _ui_add_futon
@export_tool_button("Add Partition", "Add") var add_partition_button: Callable = _ui_add_partition
@export_tool_button("Add Chair", "Add") var add_chair_button: Callable = _ui_add_chair
@export_tool_button("Add Bench", "Add") var add_bench_button: Callable = _ui_add_bench
@export_tool_button("Add Counter", "Add") var add_counter_button: Callable = _ui_add_counter
@export_tool_button("Add Cupboard", "Add") var add_cupboard_button: Callable = _ui_add_cupboard
@export_tool_button("Add Wardrobe", "Add") var add_wardrobe_button: Callable = _ui_add_wardrobe
@export_tool_button("Add Fountain", "Add") var add_fountain_button: Callable = _ui_add_fountain
@export_tool_button("Load Player Interior (engawa_cottage_kitchen)", "History") var load_player_button: Callable = _ui_load_player
@export_tool_button("Load Neighbour Interior (next_door + futon)", "History") var load_neighbour_button: Callable = _ui_load_neighbour
@export_tool_button("Clear Furniture", "Remove") var clear_furniture_button: Callable = _ui_clear_furniture

# --- Furniture item inspector (same script, child of a cottage) -------------

@export_group("Furniture item")
@export_enum("Bed", "Table", "Kitchen sink", "Pot", "Futon", "Partition", "Chair", "Bench", "Counter", "Cupboard", "Wardrobe", "Fountain") var furniture_type := 0
## Leave empty to derive the ID from a matching node name (the type, or the
## type plus "_<number>"); other names fall back to the type. Duplicate IDs
## are made unique in room(). Set explicitly for a custom ID.
@export_placeholder("Auto from node name / type")
var object_id := ""
## Direction the object faces: 0 south, 1 west, 2 north, 3 east. West and
## east swap the footprint width and height. Only non-default facing is exported.
@export_enum("South", "West", "North", "East") var facing := 0
## Optional readable label exported as "label" when nonempty.
@export var object_label := ""
## Cell offset from the furniture's top-left cell. (-1, -1) chooses a free
## adjacent cell automatically. Other values are kept if they are valid, with
## an automatic fallback and an editor warning otherwise. A blocked interaction
## cell exports the furniture's own cell as a placeholder instead of dropping
## it. Ignored for partitions: they need no interaction; room() writes their
## own cell as the schema placeholder and never reserves a floor port for them.
@export var interaction_offset := Vector2i(-1, -1)

var _refresh_queued := false
var _last_signature := ""
var _futon_texture: Texture2D

# --- Role and lifecycle -----------------------------------------------------

func _is_furniture_item() -> bool:
	var parent := get_parent()
	return parent != null and parent.has_method("_furniture_children") and parent.has_method("room") and parent.has_method("site")

func _validate_property(property: Dictionary) -> void:
	var is_item := _is_furniture_item()
	if is_item and property.name in ROOT_ONLY_PROPERTIES:
		property.usage = int(property.usage) & ~PROPERTY_USAGE_EDITOR
	elif not is_item and property.name in ITEM_ONLY_PROPERTIES:
		property.usage = int(property.usage) & ~PROPERTY_USAGE_EDITOR

func _enter_tree() -> void:
	var item := _is_furniture_item()
	set_process(Engine.is_editor_hint() and not item)
	if not item:
		_unshare_household_resources()

## Node.duplicate() can carry the same inline Resident Spec into both nodes even
## though the spec is local to scene. When a copy joins its original under the
## same parent, give the newcomer its own specs so the two households never
## share residents. PackedScene instancing already localizes them.
func _unshare_household_resources() -> void:
	if residents.is_empty() or get_parent() == null:
		return
	var shared := {}
	for sibling in get_parent().get_children():
		if sibling == self or not (sibling is Node2D) or not ("residents" in sibling):
			continue
		for spec in sibling.get("residents"):
			if spec != null:
				shared[spec] = true
	if shared.is_empty():
		return
	var changed := false
	for index in residents.size():
		var spec: ResidentSpec = residents[index]
		if spec == null or not shared.has(spec):
			continue
		var copy := spec.duplicate() as ResidentSpec
		if copy == null:
			continue
		copy.resource_local_to_scene = true
		residents[index] = copy
		changed = true
	if changed and Engine.is_editor_hint():
		_last_signature = ""
		_request_refresh()

func _ready() -> void:
	if _is_furniture_item():
		set_process(false)
		if Engine.is_editor_hint() and is_inside_tree():
			var parent := get_parent()
			if parent != null and parent.has_method("_request_refresh"):
				parent.call("_request_refresh")
		return
	if not Engine.is_editor_hint():
		set_process(false)
		# Undo an editor preview depth that happened to be saved.
		set_z_index(_base_depth())
		return
	set_process(true)
	set_position(_snap_vector(position))
	_last_signature = ""
	_request_refresh()

## Intercept outside writes to position (Inspector, native drag, UndoRedo).
## The native setter below avoids recursion and keeps Godot's own undo valid.
func _set(property: StringName, value: Variant) -> bool:
	if property == &"position" and value is Vector2:
		set_position(_snap_vector(value as Vector2))
		if is_inside_tree():
			if not _is_furniture_item() and not Engine.is_editor_hint():
				set_z_index(_base_depth())
			elif Engine.is_editor_hint():
				if _is_furniture_item():
					queue_redraw()
					var parent := get_parent()
					if parent != null and parent.has_method("_request_refresh"):
						parent.call("_request_refresh")
				else:
					_request_refresh()
		return true
	return false

func _snap_vector(value: Vector2) -> Vector2:
	return Vector2(roundi(value.x / float(CELL)) * CELL, roundi(value.y / float(CELL)) * CELL)

func _process(_delta: float) -> void:
	if not Engine.is_editor_hint() or _is_furniture_item() or not is_inside_tree():
		return
	# Godot's 2D viewport drag uses native set_position/_edit_set_position and
	# _edit_set_state for undo, which bypass Object._set. Catch those writes on
	# the next frame so normal dragging, nudging and redo still land on cells.
	var moved := false
	var snapped_self := _snap_vector(position)
	if snapped_self != position:
		set_position(snapped_self)
		moved = true
	for item in _furniture_children():
		var snapped_item := _snap_vector(item.position)
		if snapped_item != item.position:
			item.set_position(snapped_item)
			item.queue_redraw()
			moved = true
	if moved:
		_last_signature = ""
	_refresh_editor()

func _request_refresh() -> void:
	if not Engine.is_editor_hint() or _is_furniture_item() or not is_inside_tree() or _refresh_queued:
		return
	_refresh_queued = true
	_refresh_editor.call_deferred()

func _refresh_editor(force := false) -> void:
	_refresh_queued = false
	if not Engine.is_editor_hint() or _is_furniture_item() or not is_inside_tree():
		return
	var signature := _signature()
	if not force and signature == _last_signature:
		return
	_last_signature = signature
	if get_parent() != null and get_parent().has_method("_schedule"):
		get_parent()._schedule()
	set_z_index(4095 if preview_interior else _base_depth())
	queue_redraw()
	for item in _furniture_children():
		item.queue_redraw()
	update_configuration_warnings()

func _signature() -> String:
	var parts := PackedStringArray([
		String(name), str(position), str(roof), str(facade_art), str(room_id), str(preview_interior),
		str(use_facade_kit), str(roof_style), str(front_style), str(starting_food),
		str(building_width), str(building_depth), str(entrance_x), str(building_name),
		str(purpose), str(floor_style), str(wall_style),
		str(window_columns), str(solid_columns),
	])
	for spec in residents:
		if spec == null:
			parts.append("resident|<empty>")
		else:
			parts.append("resident|%s|%s|%s|%s|%s|%s|%s" % [
				spec.resident_id, spec.display_name, spec.bed_id,
				spec.appearance, spec.interest, spec.hunger, spec.thirst,
			])
	for item in _furniture_children():
		parts.append("%s|%s|%s|%s|%s|%s|%s" % [
			item.name, str(item.get("furniture_type")), str(item.get("object_id")),
			str(item.get("facing")), str(item.get("object_label")),
			str(item.get("interaction_offset")), str(item.position),
		])
	return "~".join(parts)

## --- Building geometry ------------------------------------------------------

## Outer footprint in cells, including the one-cell wall shell.
func footprint_size() -> Vector2i:
	return Vector2i(
		clampi(int(building_width), MIN_BUILDING_WIDTH, MAX_BUILDING_WIDTH),
		clampi(int(building_depth), MIN_BUILDING_DEPTH, MAX_BUILDING_DEPTH)
	)

## Walkable floor size: the outer footprint minus the one-cell shell.
func floor_size() -> Vector2i:
	var outer := footprint_size()
	return Vector2i(outer.x - 2, outer.y - 2)

## Effective south entrance column from the left, clamped to 1..width - 2.
func effective_entrance_x() -> int:
	return clampi(int(entrance_x), 1, footprint_size().x - 2)

## Floor cell just inside the south entrance. Every reachable route starts here.
func entrance_cell() -> Vector2i:
	var outer := footprint_size()
	return Vector2i(effective_entrance_x() - 1, outer.y - 3)

func _effective_purpose() -> String:
	var chosen := String(purpose).strip_edges()
	return chosen if chosen in PURPOSES else "residential"

func _uses_modular_facade() -> bool:
	var outer := footprint_size()
	return outer != Vector2i(DEFAULT_BUILDING_WIDTH, DEFAULT_BUILDING_DEPTH) \
		or effective_entrance_x() != DEFAULT_ENTRANCE_X \
		or not window_columns.is_empty() or not solid_columns.is_empty()

func _uses_modular_interior() -> bool:
	var outer := footprint_size()
	return outer != Vector2i(DEFAULT_BUILDING_WIDTH, DEFAULT_BUILDING_DEPTH) \
		or effective_entrance_x() != DEFAULT_ENTRANCE_X \
		or int(floor_style) != 0 or int(wall_style) != 0

func _clean_column_list(source: PackedInt32Array, property_name: String, width: int, door: int, warnings: PackedStringArray) -> PackedInt32Array:
	var result := PackedInt32Array()
	var seen := {}
	for raw in source:
		var column := int(raw)
		if column < 1 or column > width - 2:
			warnings.append("%s column %d is outside 1..%d and is ignored." % [property_name, column, width - 2])
			continue
		if column == door:
			warnings.append("%s column %d is the door column; the door wins and the override is ignored." % [property_name, column])
			continue
		if seen.has(column):
			warnings.append("%s column %d is listed more than once; the duplicate is ignored." % [property_name, column])
			continue
		seen[column] = true
		result.append(column)
	result.sort()
	return result

func _sanitized_columns() -> Dictionary:
	var warnings := PackedStringArray()
	var width := footprint_size().x
	var door := effective_entrance_x()
	var solids := _clean_column_list(solid_columns, "solid_columns", width, door, warnings)
	var windows := _clean_column_list(window_columns, "window_columns", width, door, warnings)
	var solid_lookup := {}
	for column in solids:
		solid_lookup[column] = true
	var kept_windows := PackedInt32Array()
	for column in windows:
		if solid_lookup.has(column):
			warnings.append("window_columns column %d is also listed in solid_columns; the solid wall wins and the window is ignored." % column)
		else:
			kept_windows.append(column)
	return {"warnings": warnings, "windows": kept_windows, "solids": solids}

func resolved_window_columns() -> PackedInt32Array:
	return _sanitized_columns()["windows"]

func resolved_solid_columns() -> PackedInt32Array:
	return _sanitized_columns()["solids"]

## Editor/test warnings for building geometry, column overrides, facade_art and
## purpose. room_warnings() includes these so Inspector and tests see them.
func building_warnings() -> PackedStringArray:
	var warnings := PackedStringArray()
	warnings.append_array(_sanitized_columns()["warnings"])
	var raw_purpose := String(purpose).strip_edges()
	if not raw_purpose.is_empty() and not (raw_purpose in PURPOSES):
		warnings.append("Purpose '%s' is not one of: %s; use residential instead." % [raw_purpose, ", ".join(PURPOSES)])
	if facade_art != null and _uses_modular_facade():
		warnings.append("Facade Art does not fit custom dimensions or column overrides and is not stretched; the modular facade is drawn instead. Keep the default 10 x 8 shell with the door at column 4 to use Facade Art.")
	return warnings

# --- Public data contract ---------------------------------------------------

## Top-left cell of the outer footprint in Town's editor grid.
func origin_cell() -> Vector2i:
	return Vector2i(roundi(position.x / float(CELL)), roundi(position.y / float(CELL)))

func resolved_room_id() -> String:
	var explicit := room_id.strip_edges()
	if not explicit.is_empty():
		return explicit
	var slug := _slugify(String(name))
	return slug if not slug.is_empty() else "room"

## { "roomId": String, "origin": { "x": int, "y": int } }
## Adds entranceX only when it differs from 4, purpose only when not
## residential, and displayName only when building_name is nonempty.
func site() -> Dictionary:
	var origin := origin_cell()
	var result := {"roomId": resolved_room_id(), "origin": {"x": origin.x, "y": origin.y}}
	var entrance := effective_entrance_x()
	if entrance != DEFAULT_ENTRANCE_X:
		result["entranceX"] = entrance
	var chosen_purpose := _effective_purpose()
	if chosen_purpose != "residential":
		result["purpose"] = chosen_purpose
	var display := String(building_name).strip_edges()
	if not display.is_empty():
		result["displayName"] = display
	return result

func facade() -> String:
	return "neighbour" if int(roof) == ROOF_RED else "cottage"

func facade_texture() -> Texture2D:
	# Custom geometry or column overrides use the modular exterior. The old
	# locked 176 x 160 facades are never stretched over a different shell.
	if _uses_modular_facade():
		var outer := footprint_size()
		var columns := _sanitized_columns()
		return MODULAR_EXTERIOR.texture(
			outer.x, outer.y, effective_entrance_x(),
			int(roof_style), int(front_style),
			columns["windows"], columns["solids"])
	# The kit overrides Facade Art and Roof while on, without clearing either,
	# so switching it back off restores the previous facade exactly.
	if use_facade_kit:
		return FACADE_KIT.texture(int(roof_style), int(front_style))
	if facade_art != null:
		return facade_art
	return NEIGHBOUR_TEXTURE if int(roof) == ROOF_RED else COTTAGE_TEXTURE

## Interior shell matching the current footprint, entrance and finishes. The
## original 160 x 128 inside.png is returned for unchanged defaults.
func interior_texture() -> Texture2D:
	if _uses_modular_interior():
		var outer := footprint_size()
		return MODULAR_INTERIOR.texture(
			outer.x, outer.y, effective_entrance_x(),
			int(floor_style), int(wall_style))
	return INSIDE_TEXTURE

## { "id": String, "width": int, "height": int, "objects": [...] }.
## Width and height are the walkable floor (outer footprint minus two).
## Furniture outside the room or overlapping an earlier solid piece is left
## out with an editor warning. A blocked interaction cell never drops the
## object: its own cell is exported as a placeholder and "allowBlocked": true
## is added only when the room needs that allowance.
func room() -> Dictionary:
	var layout := _build_layout()
	var size := floor_size()
	var result := {
		"id": resolved_room_id(),
		"width": size.x,
		"height": size.y,
		"objects": layout["objects"],
	}
	if bool(layout.get("allow_blocked", false)):
		result["allowBlocked"] = true
	return result

## Human-readable issues behind room()'s filtering, for editor warnings/tests.
func room_warnings() -> PackedStringArray:
	var warnings: PackedStringArray = _build_layout()["warnings"]
	for warning in building_warnings():
		if not warnings.has(warning):
			warnings.append(warning)
	return warnings

# --- Authored household (extra cottages) ------------------------------------

func _household_authored() -> bool:
	return not residents.is_empty() or int(starting_food) != 0

func _object_template(object_id: String) -> String:
	return "kitchen_sink" if object_id.begins_with("kitchen_sink") else object_id.split("_")[0]

## Local household issues using only this cottage (and the built-in resident
## IDs as reserved). Town.household_warnings() adds the town-wide ID pool.
func household_warnings() -> PackedStringArray:
	var used_ids := {}
	for reserved in ResidentSpec.CORE_RESIDENT_IDS:
		used_ids[reserved] = true
	return household_report(used_ids)["warnings"]

## Validates this cottage as an authored household. `used_ids` is shared across
## Town so duplicate resident IDs are suffixed consistently everywhere.
## Returns { present, entry, warnings, blockers }:
##   entry    -> { roomId, food, residents: [...] } when present is true
##   warnings -> every authoring issue (also used by the Inspector)
##   blockers -> the subset where authored data is left out of households
## Core homes and cottages without residents return present = false.
func household_report(used_ids: Dictionary, explicit_ids: Dictionary = {}) -> Dictionary:
	var warnings := PackedStringArray()
	var blockers := PackedStringArray()
	if _is_furniture_item():
		return {"present": false, "entry": {}, "warnings": warnings, "blockers": blockers}
	var room_key := resolved_room_id()
	if room_key in ResidentSpec.CORE_ROOM_IDS:
		if _household_authored():
			var message := "'%s' is one of the three built-in homes and keeps its simulation household. Remove Residents and Starting Food here, or move them to an extra cottage." % room_key
			warnings.append(message)
			blockers.append(message)
		return {"present": false, "entry": {}, "warnings": warnings, "blockers": blockers}
	if residents.is_empty():
		if int(starting_food) != 0:
			warnings.append("Starting Food %d in '%s' is ignored until at least one resident is added." % [int(starting_food), room_key])
		return {"present": false, "entry": {}, "warnings": warnings, "blockers": blockers}
	if not ResidentSpec.is_valid_id(room_key):
		var message := "Household room ID '%s' needs lowercase letters, digits and underscores, starting with a letter." % room_key
		warnings.append(message)
		blockers.append(message)
		return {"present": false, "entry": {}, "warnings": warnings, "blockers": blockers}
	var food := int(starting_food)
	if food < 0 or food > ResidentSpec.MAX_FOOD:
		warnings.append("Starting Food %d in '%s' is outside 0..%d; households use %d instead." % [
			food, room_key, ResidentSpec.MAX_FOOD, clampi(food, 0, ResidentSpec.MAX_FOOD)])
		food = clampi(food, 0, ResidentSpec.MAX_FOOD)

	# Required kitchen objects use the stable IDs the simulation looks up.
	var has_table := false
	var has_sink := false
	var beds := {}
	for raw in room()["objects"]:
		var obj: Dictionary = raw
		var object_id := String(obj["id"])
		if object_id == "table":
			has_table = true
		elif object_id == "kitchen_sink":
			has_sink = true
		if _object_template(object_id) in ["bed", "futon"]:
			beds[object_id] = true
	if not has_table or not has_sink:
		var missing := PackedStringArray()
		if not has_table:
			missing.append("'table'")
		if not has_sink:
			missing.append("'kitchen_sink'")
		var message := "Household in '%s' needs an exported %s object in this room (with that exact ID) before residents can live here." % [room_key, " and ".join(missing)]
		warnings.append(message)
		blockers.append(message)
		return {"present": false, "entry": {}, "warnings": warnings, "blockers": blockers}

	var bed_choices := PackedStringArray(beds.keys())
	bed_choices.sort()
	var accepted: Array = []
	var used_beds := {}
	for index in residents.size():
		var spec: ResidentSpec = residents[index]
		var slot := index + 1
		if spec == null:
			var message := "Resident slot %d in '%s' is empty; create a Resident Spec or remove the slot." % [slot, room_key]
			warnings.append(message)
			blockers.append(message)
			continue
		var base_id := String(spec.resident_id).strip_edges()
		if not ResidentSpec.is_valid_id(base_id):
			var message := "Resident slot %d in '%s' needs a Resident ID such as 'yui' or 'taro_2': lowercase letters, digits and underscores, starting with a letter (got '%s')." % [slot, room_key, spec.resident_id]
			warnings.append(message)
			blockers.append(message)
			continue
		var display := String(spec.display_name).strip_edges()
		if display.is_empty():
			var message := "Resident '%s' in '%s' needs a Display Name." % [base_id, room_key]
			warnings.append(message)
			blockers.append(message)
			continue
		var bed_key := String(spec.bed_id).strip_edges()
		if bed_key.is_empty() or not beds.has(bed_key):
			var offer := "a bed or futon in this room" if bed_choices.is_empty() else "one of: %s" % ", ".join(bed_choices)
			var message := ""
			if bed_key.is_empty():
				message = "Resident '%s' in '%s' needs a Bed ID. Use %s." % [display, room_key, offer]
			else:
				message = "Bed ID '%s' for resident '%s' in '%s' is not a bed or futon in this room. Use %s." % [bed_key, display, room_key, offer]
			warnings.append(message)
			blockers.append(message)
			continue
		if used_beds.has(bed_key):
			var message := "Bed '%s' in '%s' is already assigned to '%s'; '%s' needs a different bed or futon." % [bed_key, room_key, used_beds[bed_key], display]
			warnings.append(message)
			blockers.append(message)
			continue
		var appearance := int(spec.appearance)
		if appearance < 0 or appearance > ResidentSpec.MAX_APPEARANCE:
			warnings.append("Appearance %d for resident '%s' in '%s' is outside 0..%d; households use %d instead." % [
				appearance, display, room_key, ResidentSpec.MAX_APPEARANCE, clampi(appearance, 0, ResidentSpec.MAX_APPEARANCE)])
			appearance = clampi(appearance, 0, ResidentSpec.MAX_APPEARANCE)
		var hunger := int(spec.hunger)
		if hunger < 0 or hunger > ResidentSpec.MAX_NEED:
			warnings.append("Hunger %d for resident '%s' in '%s' is outside 0..%d; households use %d instead." % [
				hunger, display, room_key, ResidentSpec.MAX_NEED, clampi(hunger, 0, ResidentSpec.MAX_NEED)])
			hunger = clampi(hunger, 0, ResidentSpec.MAX_NEED)
		var thirst := int(spec.thirst)
		if thirst < 0 or thirst > ResidentSpec.MAX_NEED:
			warnings.append("Thirst %d for resident '%s' in '%s' is outside 0..%d; households use %d instead." % [
				thirst, display, room_key, ResidentSpec.MAX_NEED, clampi(thirst, 0, ResidentSpec.MAX_NEED)])
			thirst = clampi(thirst, 0, ResidentSpec.MAX_NEED)
		var chosen_interest := String(spec.interest).strip_edges()
		if not (chosen_interest in ResidentSpec.INTERESTS):
			warnings.append("Interest '%s' for resident '%s' in '%s' is unknown; households use 'garden' instead. Choose 'garden' or 'shore'." % [
				chosen_interest, display, room_key])
			chosen_interest = "garden"
		var chosen_stage := String(spec.life_stage).strip_edges()
		if not (chosen_stage in ResidentSpec.LIFE_STAGES):
			warnings.append("Life Stage '%s' for resident '%s' in '%s' is unknown; households use '%s' instead. Choose child, teen, adult or elder." % [
				chosen_stage, display, room_key, ResidentSpec.DEFAULT_LIFE_STAGE])
			chosen_stage = ResidentSpec.DEFAULT_LIFE_STAGE
		var chosen_age := int(spec.age)
		if chosen_age != 0 and (chosen_age < ResidentSpec.MIN_AGE or chosen_age > ResidentSpec.MAX_AGE):
			warnings.append("Age %d for resident '%s' in '%s' must be 0 (unset) or %d..%d; households use 0 instead." % [
				chosen_age, display, room_key, ResidentSpec.MIN_AGE, ResidentSpec.MAX_AGE])
			chosen_age = 0
		var chosen_occupation := String(spec.occupation).strip_edges()
		var unique := base_id
		var suffix := 2
		# Never let an earlier copy claim a later person's explicit ID. A
		# family link to yui_2 must not silently become a link to a second yui.
		while used_ids.has(unique) or (unique != base_id and explicit_ids.has(unique)):
			unique = "%s_%d" % [base_id, suffix]
			suffix += 1
		if unique != base_id:
			if base_id in ResidentSpec.CORE_RESIDENT_IDS:
				warnings.append("Resident ID '%s' belongs to a built-in resident. Households use '%s' for '%s' in '%s' instead; choose a new stable ID." % [
					base_id, unique, display, room_key])
			else:
				warnings.append("Resident ID '%s' is already used in this town. Households use '%s' for '%s' in '%s' instead; give each resident a unique stable ID." % [
					base_id, unique, display, room_key])
		used_ids[unique] = true
		used_beds[bed_key] = display
		var resident_entry := {
			"id": unique,
			"name": display,
			"bedId": bed_key,
			"appearance": appearance,
			"interest": chosen_interest,
			"hunger": hunger,
			"thirst": thirst,
		}
		# Omit optional/default fields so existing households export unchanged.
		if chosen_stage != ResidentSpec.DEFAULT_LIFE_STAGE:
			resident_entry["lifeStage"] = chosen_stage
		if chosen_age != 0:
			resident_entry["age"] = chosen_age
		if not chosen_occupation.is_empty():
			resident_entry["occupation"] = chosen_occupation
		if bool(spec.vary_leisure):
			resident_entry["varyLeisure"] = true
		if bool(spec.vary_needs):
			resident_entry["varyNeeds"] = true
		accepted.append(resident_entry)
	if accepted.is_empty():
		return {"present": false, "entry": {}, "warnings": warnings, "blockers": blockers}
	var entry := {"roomId": room_key, "food": food, "residents": accepted}
	return {"present": true, "entry": entry, "warnings": warnings, "blockers": blockers}

# --- Originals --------------------------------------------------------------

static func original_ids() -> PackedStringArray:
	return PackedStringArray(ORIGINALS.keys())

## Factory for scripts and migrations. The caller adds the node to Town and
## sets owner when it must be saved. Preview stays off by default.
static func make_original(original: String, origin: Vector2i = Vector2i.ZERO, preview := false) -> Node2D:
	if not ORIGINALS.has(original):
		push_error("Cottage.make_original: unknown original room '%s'. Use engawa_cottage_kitchen or next_door." % original)
		return null
	var packed := load("res://world/cottage.tscn") as PackedScene
	if packed == null:
		push_error("Cottage.make_original: could not load res://world/cottage.tscn.")
		return null
	var cottage := packed.instantiate() as Node2D
	if cottage == null:
		push_error("Cottage.make_original: cottage.tscn does not have a Node2D root.")
		return null
	cottage.call("apply_original_room", original, preview)
	cottage.set_position(Vector2(origin.x * CELL, origin.y * CELL))
	return cottage

## Rebuild this cottage as one of the two originals. Direct (not UndoRedo);
## the Inspector buttons use a single native undo action instead.
func apply_original_room(original: String, preview := false) -> bool:
	if _is_furniture_item():
		return false
	if not ORIGINALS.has(original):
		push_error("Cottage.apply_original_room: unknown original room '%s'. Use engawa_cottage_kitchen or next_door." % original)
		return false
	var new_items := _build_original_nodes(original)
	for item in _furniture_children():
		remove_child(item)
		item.free()
	for index in new_items.size():
		add_child(new_items[index])
		move_child(new_items[index], index)
	room_id = original
	roof = int(ORIGINALS[original]["roof"])
	preview_interior = preview
	# The built-in originals are authored for the unchanged 10 x 8 shell.
	building_width = DEFAULT_BUILDING_WIDTH
	building_depth = DEFAULT_BUILDING_DEPTH
	entrance_x = DEFAULT_ENTRANCE_X
	floor_style = 0
	wall_style = 0
	window_columns = PackedInt32Array()
	solid_columns = PackedInt32Array()
	_after_direct_change()
	return true

## Script/test helper for adding one item directly. In the editor prefer the
## Inspector's Add buttons so Ctrl+Z covers the change.
func add_furniture(kind: String, cell: Vector2i, explicit_id := "", offset := Vector2i(-1, -1), facing_value := 0, label := "") -> Node2D:
	if _is_furniture_item():
		return null
	var canonical := _canonical_kind(kind)
	if canonical.is_empty():
		push_error("Cottage.add_furniture: unknown furniture kind '%s'." % kind)
		return null
	var item := _make_furniture_node(canonical, cell, explicit_id, offset, "", facing_value, label)
	add_child(item)
	_after_direct_change()
	return item

func _build_original_nodes(original: String) -> Array[Node2D]:
	var nodes: Array[Node2D] = []
	for spec: Dictionary in ORIGINALS[original]["objects"]:
		var kind: String = spec["kind"]
		nodes.append(_make_furniture_node(kind, spec["cell"], "", spec["offset"], kind))
	return nodes

func _after_direct_change() -> void:
	if Engine.is_editor_hint() and is_inside_tree() and not _is_furniture_item():
		_last_signature = ""
		_request_refresh()
		update_configuration_warnings()

# --- Furniture helpers ------------------------------------------------------

func _canonical_kind(kind: String) -> String:
	match kind.strip_edges().to_lower():
		"bed": return "bed"
		"table": return "table"
		"kitchen_sink", "sink", "kitchen sink": return "kitchen_sink"
		"pot": return "pot"
		"futon": return "futon"
		"partition", "partition wall", "partition_wall": return "partition"
		"chair": return "chair"
		"bench": return "bench"
		"counter": return "counter"
		"cupboard": return "cupboard"
		"wardrobe": return "wardrobe"
		"fountain", "water fountain": return "fountain"
	return ""

func _kind_index(kind: String) -> int:
	return maxi(0, KIND_ORDER.find(kind))

func _kind_key(index: int) -> String:
	return KIND_ORDER[clampi(index, 0, KIND_ORDER.size() - 1)]

func _next_furniture_name(kind: String) -> String:
	var existing := {}
	for child in get_children():
		existing[String(child.name)] = true
	var name_candidate := kind
	var suffix := 2
	while existing.has(name_candidate):
		name_candidate = "%s_%d" % [kind, suffix]
		suffix += 1
	return name_candidate

func _make_furniture_node(kind: String, cell: Vector2i, explicit_id := "", offset := Vector2i(-1, -1), node_name := "", facing_value := 0, label := "") -> Node2D:
	var item := Node2D.new()
	item.set_script(get_script())
	item.name = node_name if not node_name.is_empty() else _next_furniture_name(kind)
	item.set("furniture_type", _kind_index(kind))
	item.set("object_id", explicit_id)
	item.set("facing", posmod(int(facing_value), 4))
	item.set("object_label", label)
	item.set("interaction_offset", offset)
	# Same script, so use the native setter: already snapped, no _set callback.
	item.set_position(Vector2(cell.x + FLOOR_ORIGIN.x, cell.y + FLOOR_ORIGIN.y) * float(CELL))
	return item

func _furniture_children() -> Array[Node2D]:
	var items: Array[Node2D] = []
	for child in get_children():
		if child is Node2D and child.has_method("_is_furniture_item"):
			if bool(child.call("_is_furniture_item")):
				items.append(child as Node2D)
	return items

func _item_cell(item: Node2D, kind: String) -> Vector2i:
	var raw := Vector2i(
		roundi(item.position.x / float(CELL)) - FLOOR_ORIGIN.x,
		roundi(item.position.y / float(CELL)) - FLOOR_ORIGIN.y
	)
	return raw

func _first_free_cell(kind: String, ignored: Node2D = null) -> Vector2i:
	var def: Dictionary = FURNITURE[kind]
	var width: int = def["width"]
	var height: int = def["height"]
	var occupied: Array[Dictionary] = []
	var used_ports: Array[Vector2i] = []
	var records := _build_layout()["records"] as Array
	for raw_record in records:
		var record: Dictionary = raw_record
		if bool(record["exported"]) and record["node"] != ignored:
			occupied.append({"cell": record["cell"], "width": record["width"], "height": record["height"]})
			# Partitions never own a floor port; their placeholder is their own cell.
			if String(record["kind"]) != PARTITION_KIND:
				used_ports.append(record["port"])
	var fallback := Vector2i(-1, -1)
	var room_size := floor_size()
	for y in range(0, room_size.y - height + 1):
		for x in range(0, room_size.x - width + 1):
			var cell := Vector2i(x, y)
			var free := true
			for other in occupied:
				if _rects_overlap(cell, width, height, other["cell"], other["width"], other["height"]):
					free = false
					break
			if not free:
				continue
			# Prefer a cell that leaves every existing interaction point open;
			# this stops Add buttons from silently triggering fallbacks in the
			# original layouts. If none exists, use the first free footprint.
			var covers_port := false
			for port in used_ports:
				if _point_in_rect(port, cell, width, height):
					covers_port = true
					break
			if not covers_port:
				return cell
			if fallback.x < 0:
				fallback = cell
	return fallback

# --- Layout: IDs, footprints, interaction points, validation ----------------

static func _slugify(text: String) -> String:
	var out := ""
	for index in text.length():
		var code := text.unicode_at(index)
		if code >= 65 and code <= 90: # A-Z
			var previous := text.unicode_at(index - 1) if index > 0 else 0
			var previous_is_lower_or_digit := (previous >= 97 and previous <= 122) or (previous >= 48 and previous <= 57)
			if previous_is_lower_or_digit and not out.is_empty() and not out.ends_with("_"):
				out += "_"
			out += char(code + 32)
		elif code >= 97 and code <= 122: # a-z
			out += char(code)
		elif code >= 48 and code <= 57: # 0-9
			out += char(code)
		elif not out.is_empty() and not out.ends_with("_"):
			out += "_"
	out = out.strip_edges().trim_prefix("_").trim_suffix("_")
	while out.contains("__"):
		out = out.replace("__", "_")
	if out.is_empty():
		return ""
	# Godot duplicates nodes as "Table2". Turn a trailing number into "_2" so
	# the template prefix rule stays "<template>" or "<template>_<number>".
	var digit_start := out.length()
	while digit_start > 0 and out.unicode_at(digit_start - 1) >= 48 and out.unicode_at(digit_start - 1) <= 57:
		digit_start -= 1
	if digit_start > 0 and digit_start < out.length() and out.unicode_at(digit_start - 1) != 95:
		out = out.substr(0, digit_start) + "_" + out.substr(digit_start)
	return out

func _auto_base_id(item: Node2D, kind: String) -> String:
	var raw := String(item.name)
	if raw.begins_with("@"):
		return kind
	var slug := _slugify(raw)
	if slug.is_empty():
		return kind
	# Auto IDs must stay capability-friendly: <template> or <template>_<number>.
	if slug == kind:
		return slug
	if slug.begins_with(kind + "_") and slug.substr(kind.length() + 1).is_valid_int():
		return slug
	return kind

func _base_object_id(item: Node2D, kind: String) -> String:
	var explicit := String(item.get("object_id")).strip_edges()
	if not explicit.is_empty():
		return explicit if explicit == kind or explicit.begins_with(kind + "_") else kind + "_" + _slugify(explicit)
	return _auto_base_id(item, kind)

func _build_layout() -> Dictionary:
	var warnings := PackedStringArray()
	var records: Array[Dictionary] = []
	for item in _furniture_children():
		var type_index := int(item.get("furniture_type"))
		if type_index < 0 or type_index >= KIND_ORDER.size():
			warnings.append("Furniture '%s' has an unknown furniture type; treating it as a bed." % item.name)
			type_index = 0
		var kind := _kind_key(type_index)
		var def: Dictionary = FURNITURE[kind]
		var facing_value := posmod(int(item.get("facing")), 4)
		var base_width := int(def["width"])
		var base_height := int(def["height"])
		var width := base_width
		var height := base_height
		if facing_value % 2 == 1:
			width = base_height
			height = base_width
		records.append({
			"node": item,
			"kind": kind,
			"cell": _item_cell(item, kind),
			"width": width,
			"height": height,
			"facing": facing_value,
			"label": String(item.get("object_label")).strip_edges(),
			"offset": item.get("interaction_offset") as Vector2i,
			"base_id": _base_object_id(item, kind),
			"id": "",
			"exported": false,
			"port": Vector2i(-1, -1),
			"port_custom": false,
			"port_fallback": false,
			"port_placeholder": false,
		})

	# Stable, unique IDs in tree order. Explicit duplicates (and the rare
	# duplicate auto name) get _2, _3, ... so room() always passes validation.
	var used_ids := {}
	for record in records:
		var base: String = record["base_id"]
		var unique := base
		var suffix := 2
		while used_ids.has(unique):
			unique = "%s_%d" % [base, suffix]
			suffix += 1
		if unique != base:
			warnings.append("Furniture '%s' shares the ID '%s'; room() uses '%s' instead." % [record["node"].name, base, unique])
		record["id"] = unique
		used_ids[unique] = true

	# Keep valid, non-overlapping footprints in tree order. Omitted items stay
	# visible in the preview with a red outline and a warning; resizing the
	# building never deletes misplaced furniture.
	var accepted: Array[Dictionary] = []
	var room_size := floor_size()
	for record in records:
		var cell: Vector2i = record["cell"]
		var width: int = record["width"]
		var height: int = record["height"]
		var reason := ""
		if not _footprint_in_room(cell, width, height):
			reason = "is outside the %d x %d floor" % [room_size.x, room_size.y]
		else:
			for other in accepted:
				if _rects_overlap(cell, width, height, other["cell"], other["width"], other["height"]):
					reason = "overlaps '%s'" % other["id"]
					break
		if not reason.is_empty():
			warnings.append("Furniture '%s' %s and is left out of room() until it is moved." % [record["id"], reason])
			continue
		record["exported"] = true
		accepted.append(record)

	# Interaction points: custom offset when valid, otherwise automatic.
	# Partitions only carry their own cell as a schema placeholder; they do not
	# take part in port assignment or reserve any floor cell. A real object
	# with no usable cell keeps its own cell as a placeholder instead of being
	# dropped.
	warnings.append_array(_assign_ports_sequential(accepted))
	# A wall without a doorway gap, or furniture across the entrance, must be
	# visible while authoring even though it is advisory for export.
	var access_flags := {}
	warnings.append_array(_accessibility_warnings(records, access_flags))
	var allow_blocked := bool(access_flags.get("blocked", false))
	for record in records:
		if bool(record["exported"]) and bool(record.get("port_placeholder", false)):
			allow_blocked = true

	var objects: Array[Dictionary] = []
	for record in records:
		if not bool(record["exported"]):
			continue
		var cell: Vector2i = record["cell"]
		var port: Vector2i = record["port"]
		var exported: Dictionary = {
			"id": String(record["id"]),
			"position": {"x": cell.x, "y": cell.y},
			"interactionPoint": {"x": port.x, "y": port.y},
			"width": int(record["width"]),
			"height": int(record["height"]),
		}
		var facing_value := int(record.get("facing", 0))
		if facing_value != 0:
			exported["facing"] = facing_value
		var label := String(record.get("label", "")).strip_edges()
		if not label.is_empty():
			exported["label"] = label
		objects.append(exported)
	return {"records": records, "objects": objects, "warnings": warnings, "allow_blocked": allow_blocked}

func _footprint_in_room(cell: Vector2i, width: int, height: int) -> bool:
	var room_size := floor_size()
	return cell.x >= 0 and cell.y >= 0 and cell.x + width <= room_size.x and cell.y + height <= room_size.y

func _rects_overlap(a: Vector2i, aw: int, ah: int, b: Vector2i, bw: int, bh: int) -> bool:
	return a.x < b.x + bw and a.x + aw > b.x and a.y < b.y + bh and a.y + ah > b.y

func _point_in_rect(point: Vector2i, cell: Vector2i, width: int, height: int) -> bool:
	return point.x >= cell.x and point.x < cell.x + width and point.y >= cell.y and point.y < cell.y + height

func _port_is_free(point: Vector2i, accepted: Array[Dictionary], used_ports: Dictionary) -> bool:
	var room_size := floor_size()
	if point.x < 0 or point.y < 0 or point.x >= room_size.x or point.y >= room_size.y:
		return false
	if used_ports.has(point):
		return false
	for record in accepted:
		if _point_in_rect(point, record["cell"], record["width"], record["height"]):
			return false
	return true

func _auto_port(record: Dictionary, accepted: Array[Dictionary], used_ports: Dictionary) -> Vector2i:
	var cell: Vector2i = record["cell"]
	var width: int = record["width"]
	var height: int = record["height"]
	# A distant free cell is not an interaction point. Never let residents use
	# a bed or cupboard through another piece of furniture.
	for x in range(cell.x, cell.x + width):
		var below := Vector2i(x, cell.y + height)
		if _port_is_free(below, accepted, used_ports):
			return below
	for y in range(cell.y, cell.y + height):
		var left := Vector2i(cell.x - 1, y)
		if _port_is_free(left, accepted, used_ports):
			return left
	for y in range(cell.y, cell.y + height):
		var right := Vector2i(cell.x + width, y)
		if _port_is_free(right, accepted, used_ports):
			return right
	for x in range(cell.x, cell.x + width):
		var above := Vector2i(x, cell.y - 1)
		if _port_is_free(above, accepted, used_ports):
			return above
	return Vector2i(-1, -1)

## Original sequential port rules for real furniture. Partitions bypass port
## assignment entirely: simulation ignores their marker, so room() writes the
## partition's own cell as a placeholder and never reserves a floor cell.
## A blocked or unusable interaction cell exports the object's own cell as a
## placeholder and keeps the object in the room.
func _assign_ports_sequential(accepted: Array[Dictionary]) -> PackedStringArray:
	var warnings := PackedStringArray()
	var used_ports := {}
	for record in accepted:
		if not record.has("port_custom"):
			record["port_custom"] = false
		if not record.has("port_fallback"):
			record["port_fallback"] = false
		if not record.has("port_placeholder"):
			record["port_placeholder"] = false
		if not record.has("exported"):
			record["exported"] = true
		if not record.has("kind"):
			record["kind"] = _kind_key(int(record.get("furniture_type", 0)))
		if String(record["kind"]) == PARTITION_KIND:
			record["port"] = record["cell"]
			record["port_custom"] = false
			record["port_fallback"] = false
			record["port_placeholder"] = false
			continue
		if not bool(record.get("exported", true)):
			continue
		var offset: Vector2i = record.get("offset", AUTO_OFFSET)
		var port := Vector2i(-1, -1)
		if offset != AUTO_OFFSET:
			var candidate: Vector2i = record["cell"] + offset
			var closest: Vector2i = offset.clamp(Vector2i.ZERO, Vector2i(int(record["width"]) - 1, int(record["height"]) - 1))
			if (offset - closest).length_squared() == 1 and _port_is_free(candidate, accepted, used_ports):
				port = candidate
				record["port_custom"] = true
			elif (offset - closest).length_squared() == 1 and record.kind in OBJECT_ART.FRONT_ACCESS:
				record.port = record.cell
				record.port_placeholder = true
				warnings.append("The front of '%s' is blocked. Turn it or clear its approach to use it." % record.id)
				continue
			else:
				record["port_fallback"] = true
				warnings.append("Furniture '%s' needs a free adjacent floor cell; room() uses an automatic point instead." % record["id"])
		if port.x < 0:
			port = _auto_port(record, accepted, used_ports)
		if port.x < 0:
			record["port"] = record["cell"]
			record["port_custom"] = false
			record["port_fallback"] = true
			record["port_placeholder"] = true
			record["exported"] = true
			warnings.append("Furniture '%s' has no free interaction cell; room() exports its own cell as a placeholder so it stays in the room." % record["id"])
			continue
		record["port"] = port
		used_ports[port] = true
	return warnings

func _reachable_cells(free_cells: Dictionary, start: Vector2i) -> Dictionary:
	var reachable := {}
	if not free_cells.has(start):
		return reachable
	reachable[start] = true
	var frontier: Array[Vector2i] = [start]
	var head := 0
	while head < frontier.size():
		var current := frontier[head]
		head += 1
		for delta: Vector2i in [Vector2i.DOWN, Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP]:
			var next := current + delta
			if free_cells.has(next) and not reachable.has(next):
				reachable[next] = true
				frontier.append(next)
	return reachable

## Editor/test warnings for a blocked front entrance and for furniture or
## floor areas cut off by furniture and partition walls. Gaps in walls are
## doorways; a wall with no gap (or a gap filled by furniture) is reported.
## These are advisory: when flags is supplied, flags["blocked"] becomes true
## so room() can add allowBlocked for the export.
func _accessibility_warnings(records: Array[Dictionary], flags: Dictionary = {}) -> PackedStringArray:
	var warnings := PackedStringArray()
	var occupied := {}
	var entrance := entrance_cell()
	var room_size := floor_size()
	var entrance_blocker := ""
	for record in records:
		if not bool(record["exported"]):
			continue
		var cell: Vector2i = record["cell"]
		for dy in range(int(record["height"])):
			for dx in range(int(record["width"])):
				var point := cell + Vector2i(dx, dy)
				occupied[point] = true
				if point == entrance and entrance_blocker.is_empty():
					entrance_blocker = String(record["id"])
	if not entrance_blocker.is_empty():
		warnings.append("Blocked entrance: '%s' covers the floor cell (%d, %d) just inside the front door. Leave that cell clear." % [entrance_blocker, entrance.x, entrance.y])
		flags["blocked"] = true
		return warnings
	var floor_free := {}
	for y in range(room_size.y):
		for x in range(room_size.x):
			var point := Vector2i(x, y)
			if not occupied.has(point):
				floor_free[point] = true
	var reachable := _reachable_cells(floor_free, entrance)
	for record in records:
		if not bool(record["exported"]) or String(record["kind"]) == PARTITION_KIND:
			continue
		var port: Vector2i = record["port"]
		if not reachable.has(port):
			warnings.append("Inaccessible furniture '%s': its interaction point (%d, %d) is unreachable from the entrance at (%d, %d); leave a gap in the partition walls as a doorway." % [record["id"], port.x, port.y, entrance.x, entrance.y])
			flags["blocked"] = true
	var cut_off := 0
	var first_cut := Vector2i(-1, -1)
	for y in range(room_size.y):
		for x in range(room_size.x):
			var point := Vector2i(x, y)
			if floor_free.has(point) and not reachable.has(point):
				cut_off += 1
				if first_cut.x < 0:
					first_cut = point
	if cut_off > 0:
		warnings.append("Inaccessible area in this room: %d floor cell(s) starting at (%d, %d) are unreachable from the entrance at (%d, %d); move furniture or leave a gap in the partition walls as a doorway." % [cut_off, first_cut.x, first_cut.y, entrance.x, entrance.y])
		flags["blocked"] = true
	return warnings

# --- Editor preview drawing (never called for gameplay) ---------------------

func _base_depth() -> int:
	return clampi((origin_cell().y + footprint_size().y) * 4, 0, 4095)

func _draw() -> void:
	if not Engine.is_editor_hint():
		return
	if _is_furniture_item():
		_draw_item_preview()
	else:
		_draw_root_preview()

func _draw_root_preview() -> void:
	if not preview_interior:
		var texture := facade_texture()
		if texture != null:
			draw_texture_rect(texture, Rect2(Vector2(-16.0, -32.0), Vector2(texture.get_size()) * 2.0), false)
		return
	var inside := interior_texture()
	if inside != null:
		draw_texture_rect(inside, Rect2(Vector2.ZERO, Vector2(inside.get_size()) * 2.0), false)
	var dims := floor_size()
	var outer := footprint_size()
	var floor_position := Vector2(FLOOR_ORIGIN) * float(CELL)
	var floor_area := Vector2(dims) * float(CELL)
	var grid_color := Color(1.0, 0.94, 0.82, 0.15)
	for x in range(1, dims.x):
		var px := floor_position.x + x * CELL
		draw_line(Vector2(px, floor_position.y), Vector2(px, floor_position.y + floor_area.y), grid_color, 1.0)
	for y in range(1, dims.y):
		var py := floor_position.y + y * CELL
		draw_line(Vector2(floor_position.x, py), Vector2(floor_position.x + floor_area.x, py), grid_color, 1.0)
	draw_rect(Rect2(floor_position, floor_area), Color(1.0, 0.9, 0.66, 0.4), false, 1.0)
	draw_rect(Rect2(Vector2.ZERO, Vector2(outer) * float(CELL)), Color("#3fc7b3"), false, 2.0)

func _texture_for_kind(kind: String, facing_value := 0) -> Texture2D:
	var texture: Texture2D = OBJECT_ART.texture(kind, posmod(int(facing_value), 4))
	if texture == null and kind == FOUNTAIN_KIND and ResourceLoader.exists("res://assets/original/seaside/fountain.png"):
		texture = load("res://assets/original/seaside/fountain.png") as Texture2D
	if texture == null and kind == "futon":
		if _futon_texture == null and ResourceLoader.exists(FUTON_PATH):
			_futon_texture = load(FUTON_PATH) as Texture2D
		return _futon_texture if _futon_texture != null else BED_TEXTURE
	return texture

func _draw_item_preview() -> void:
	var root := get_parent()
	if root == null or not bool(root.get("preview_interior")):
		return
	var layout: Dictionary = root.call("_build_layout")
	var record := {}
	for candidate: Dictionary in layout["records"]:
		if candidate["node"] == self:
			record = candidate
			break
	if record.is_empty():
		return
	var footprint_px := Vector2(float(record["width"]), float(record["height"])) * float(CELL)
	var kind := String(record["kind"])
	var cell: Vector2i = record["cell"]
	var facing_value := int(record.get("facing", 0))
	var texture := _texture_for_kind(kind, facing_value)
	if texture != null:
		var draw_size := Vector2(texture.get_size()) * 2.0
		# Partitions below the top row stay exactly on their footprint so the
		# tall wall art cannot cover the doorway cell directly above them. The
		# top row keeps the full 64 px tall art.
		if kind == PARTITION_KIND and cell.y > 0:
			draw_size.y = float(CELL)
		# Bottom-aligned like the runtime furniture sprites (pot is 8 px taller
		# than its cell; a futon falls back to the 2 x 3 bed until futon.png exists).
		draw_texture_rect(texture, Rect2(Vector2(0.0, footprint_px.y - draw_size.y), draw_size), false)
	var exported: bool = bool(record["exported"])
	var fallback: bool = bool(record["port_fallback"]) or bool(record.get("port_placeholder", false))
	var border := Color("#4fd6c2")
	if not exported:
		border = Color("#ff5d73")
	elif fallback:
		border = Color("#ffb347")
	draw_rect(Rect2(Vector2.ZERO, footprint_px), border, false, 2.0)
	if not exported:
		return
	# Partitions need no usable interaction; their exported point is only their
	# own-cell schema placeholder, so the furniture markers would be misleading.
	if kind == PARTITION_KIND:
		return
	var port: Vector2i = record["port"]
	var center := Vector2(port - cell) * float(CELL) + Vector2(CELL * 0.5, CELL * 0.5)
	var marker := Color("#7fd7ff") if bool(record["port_custom"]) else Color("#ffd166")
	if fallback:
		marker = Color("#ffb347")
	draw_circle(center, 8.0, Color(0.07, 0.07, 0.1, 0.9))
	draw_circle(center, 6.0, marker)
	draw_circle(center, 2.0, Color(0.07, 0.07, 0.1, 0.95))

# --- Editor warnings --------------------------------------------------------

func _get_configuration_warnings() -> PackedStringArray:
	if not Engine.is_editor_hint() or _is_furniture_item() or not is_inside_tree():
		return PackedStringArray()
	return _editor_warnings()

func _editor_warnings() -> PackedStringArray:
	var warnings := room_warnings()
	if room_id.strip_edges().is_empty() and _slugify(String(name)).is_empty():
		warnings.append("Set Room ID: this node name cannot produce an automatically generated ID.")
	if not scale.is_equal_approx(Vector2.ONE) or not is_zero_approx(rotation) or not is_zero_approx(skew):
		warnings.append("Reset this cottage's scale to (1, 1), rotation to 0 and skew to 0; move it in editor cells instead.")
	for item in _furniture_children():
		if not item.scale.is_equal_approx(Vector2.ONE) or not is_zero_approx(item.rotation) or not is_zero_approx(item.skew):
			warnings.append("Furniture '%s' is rotated, skewed or scaled. Reset rotation/skew to 0 and scale to (1, 1); footprints stay cell-aligned and do not rotate." % item.name)
	var origin := origin_cell()
	var outer := footprint_size()
	var map_size := _parent_map_size()
	if get_parent() != null and get_parent().has_method("_measure"):
		var bounds: Dictionary = get_parent()._measure()
		if bounds.ok and not Rect2i(bounds.origin, bounds.size).encloses(Rect2i(origin, outer)):
			warnings.append("Paint the ground under the entire cottage and doorstep.")
	elif map_size.x > 0 and map_size.y > 0:
		var fits := origin.x >= 0 and origin.y >= 0 and origin.x + outer.x <= map_size.x and origin.y + outer.y <= map_size.y
		if not fits:
			warnings.append("The %d x %d footprint at %s extends outside Town's Map Size %s." % [outer.x, outer.y, origin, map_size])
	var parent := get_parent()
	if parent != null:
		var mine := resolved_room_id()
		for sibling in parent.get_children():
			if sibling == self or not (sibling is Node2D):
				continue
			if sibling.has_method("site") and sibling.has_method("room") and sibling.has_method("facade"):
				var other: Dictionary = sibling.call("site")
				if String(other.get("roomId", "")) == mine:
					warnings.append("Room ID '%s' is also used by sibling cottage '%s'. Keep each room ID unique." % [mine, sibling.name])
	# Town tracks the resident ID pool across every cottage, so use its report
	# when available; a standalone cottage falls back to its local report.
	var house_parent := get_parent()
	if house_parent != null and house_parent.has_method("household_warnings"):
		var prefix := "%s: " % name
		for warning in house_parent.call("household_warnings"):
			var text := String(warning)
			if text.begins_with(prefix):
				warnings.append(text.substr(prefix.length()))
	else:
		warnings.append_array(household_warnings())
	return warnings

func _parent_map_size() -> Vector2i:
	var parent := get_parent()
	if parent == null:
		return Vector2i.ZERO
	for property: Dictionary in parent.get_property_list():
		if property.get("name") == "map_size":
			var value: Variant = parent.get("map_size")
			if value is Vector2i:
				return value as Vector2i
	return Vector2i.ZERO

# --- Inspector tool buttons and native editor undo --------------------------

func _ui_add_bed() -> void: _ui_add("bed")
func _ui_add_table() -> void: _ui_add("table")
func _ui_add_sink() -> void: _ui_add("kitchen_sink")
func _ui_add_pot() -> void: _ui_add("pot")
func _ui_add_futon() -> void: _ui_add("futon")
func _ui_add_partition() -> void: _ui_add("partition")
func _ui_add_chair() -> void: _ui_add("chair")
func _ui_add_bench() -> void: _ui_add("bench")
func _ui_add_counter() -> void: _ui_add("counter")
func _ui_add_cupboard() -> void: _ui_add("cupboard")
func _ui_add_wardrobe() -> void: _ui_add("wardrobe")
func _ui_add_fountain() -> void: _ui_add("fountain")
func _ui_load_player() -> void: _ui_load_original("engawa_cottage_kitchen")
func _ui_load_neighbour() -> void: _ui_load_original("next_door")

## EditorInterface is an editor-only class and is removed from export templates.
## Fetch it through Engine so this @tool script still parses in exported games.
func _editor_interface() -> Object:
	if not Engine.is_editor_hint():
		return null
	return Engine.get_singleton(&"EditorInterface")

func _editor_undo() -> Object:
	var editor := _editor_interface()
	if editor == null:
		return null
	return editor.call("get_editor_undo_redo")

func _edited_scene_root() -> Node:
	var editor := _editor_interface()
	if editor != null:
		var edited: Variant = editor.call("get_edited_scene_root")
		if edited is Node:
			return edited as Node
	return self

func _ui_add(kind: String) -> void:
	if not FURNITURE.has(kind):
		return
	var cell := _first_free_cell(kind)
	if cell.x < 0:
		cell = Vector2i.ZERO
		var room_size := floor_size()
		push_warning("No free %s footprint fits on the %d x %d floor; the new item starts at (0, 0)." % [FURNITURE[kind]["title"], room_size.x, room_size.y])
	var item := _make_furniture_node(kind, cell)
	var undo := _editor_undo()
	if undo == null:
		add_child(item)
		_after_direct_change()
		return
	var scene_root := _edited_scene_root()
	undo.create_action("Add %s" % FURNITURE[kind]["title"], UndoRedo.MERGE_DISABLE, scene_root)
	undo.add_do_method(self, "add_child", item, true)
	undo.add_do_method(item, "set_owner", scene_root)
	undo.add_do_reference(item)
	undo.add_undo_method(self, "remove_child", item)
	undo.commit_action()
	_request_refresh()
	call_deferred("_select_node", item)

func _ui_clear_furniture() -> void:
	var old_items := _furniture_children()
	if old_items.is_empty():
		return
	var undo := _editor_undo()
	if undo == null:
		for item in old_items:
			remove_child(item)
			item.free()
		_after_direct_change()
		return
	var scene_root := _edited_scene_root()
	undo.create_action("Clear Cottage Furniture", UndoRedo.MERGE_DISABLE, scene_root)
	_add_remove_items_to_undo(undo, old_items, scene_root)
	undo.commit_action()
	_request_refresh()

func _ui_load_original(original: String) -> void:
	if not ORIGINALS.has(original):
		return
	var undo := _editor_undo()
	if undo == null:
		apply_original_room(original, true)
		return
	var scene_root := _edited_scene_root()
	var old_items := _furniture_children()
	var new_items := _build_original_nodes(original)
	undo.create_action("Load %s Original Interior" % ORIGINALS[original]["title"], UndoRedo.MERGE_DISABLE, scene_root)
	undo.add_do_property(self, "room_id", original)
	undo.add_do_property(self, "roof", int(ORIGINALS[original]["roof"]))
	undo.add_do_property(self, "preview_interior", true)
	undo.add_do_property(self, "building_width", DEFAULT_BUILDING_WIDTH)
	undo.add_do_property(self, "building_depth", DEFAULT_BUILDING_DEPTH)
	undo.add_do_property(self, "entrance_x", DEFAULT_ENTRANCE_X)
	undo.add_do_property(self, "floor_style", 0)
	undo.add_do_property(self, "wall_style", 0)
	undo.add_do_property(self, "window_columns", PackedInt32Array())
	undo.add_do_property(self, "solid_columns", PackedInt32Array())
	undo.add_undo_property(self, "preview_interior", preview_interior)
	undo.add_undo_property(self, "roof", roof)
	undo.add_undo_property(self, "room_id", room_id)
	undo.add_undo_property(self, "building_width", building_width)
	undo.add_undo_property(self, "building_depth", building_depth)
	undo.add_undo_property(self, "entrance_x", entrance_x)
	undo.add_undo_property(self, "floor_style", floor_style)
	undo.add_undo_property(self, "wall_style", wall_style)
	undo.add_undo_property(self, "window_columns", window_columns)
	undo.add_undo_property(self, "solid_columns", solid_columns)
	_add_remove_items_to_undo(undo, old_items, scene_root)
	_add_new_items_to_undo(undo, new_items, scene_root)
	undo.commit_action()
	_request_refresh()

## Do: remove the existing furniture. Undo: put it back at the same indices.
func _add_remove_items_to_undo(undo: Object, items: Array[Node2D], scene_root: Node) -> void:
	for index in items.size():
		var item := items[index]
		undo.add_do_method(self, "remove_child", item)
		undo.add_undo_reference(item)
		undo.add_undo_method(self, "add_child", item, true)
		undo.add_undo_method(self, "move_child", item, index)
		undo.add_undo_method(item, "set_owner", scene_root)

## Do: add fresh furniture and give it to the edited scene. Undo: detach it.
func _add_new_items_to_undo(undo: Object, items: Array[Node2D], scene_root: Node) -> void:
	for index in items.size():
		var item := items[index]
		undo.add_do_method(self, "add_child", item, true)
		undo.add_do_method(self, "move_child", item, index)
		undo.add_do_method(item, "set_owner", scene_root)
		undo.add_do_reference(item)
		undo.add_undo_method(self, "remove_child", item)

func _select_node(node: Node) -> void:
	var editor := _editor_interface()
	if editor != null and is_instance_valid(node):
		editor.call("edit_node", node)
