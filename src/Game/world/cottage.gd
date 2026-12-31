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
##
## Data contract (safe at runtime and during export):
##   site()   -> { roomId, origin: {x, y} }  in editor cells
##   room()   -> { id, width, height, objects: [...] } matching rooms.json
##   facade() -> "cottage" (blue roof) or "neighbour" (red roof)
##
## Nothing is drawn outside the editor. C# runtime drawing reads the data.

const CELL := 32
const ROOM_WIDTH := 8
const ROOM_HEIGHT := 6
const FOOTPRINT_SIZE := Vector2i(10, 8)
const FLOOR_ORIGIN := Vector2i(1, 1)
const ROOF_BLUE := 0
const ROOF_RED := 1

const KIND_ORDER := ["bed", "table", "kitchen_sink", "pot", "futon"]
const FURNITURE := {
	"bed": {"title": "Bed", "width": 2, "height": 3},
	"table": {"title": "Table", "width": 2, "height": 2},
	"kitchen_sink": {"title": "Kitchen sink", "width": 1, "height": 1},
	"pot": {"title": "Pot", "width": 1, "height": 1},
	"futon": {"title": "Futon", "width": 2, "height": 2},
}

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
const INSIDE_TEXTURE := preload("res://assets/original/seaside/inside.png")
const BED_TEXTURE := preload("res://assets/original/seaside/bed.png")
const TABLE_TEXTURE := preload("res://assets/original/seaside/table.png")
const SINK_TEXTURE := preload("res://assets/original/seaside/sink.png")
const POT_TEXTURE := preload("res://assets/original/seaside/pot.png")
const FUTON_PATH := "res://assets/original/seaside/futon.png"

const ROOT_ONLY_PROPERTIES := [
	"roof", "facade_art", "room_id", "preview_interior",
	"add_bed_button", "add_table_button", "add_sink_button", "add_pot_button", "add_futon_button",
	"load_player_button", "load_neighbour_button", "clear_furniture_button",
]
const ITEM_ONLY_PROPERTIES := ["furniture_type", "object_id", "interaction_offset"]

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

@export_group("Furniture tools")
@export_tool_button("Add Bed", "Add") var add_bed_button: Callable = _ui_add_bed
@export_tool_button("Add Table", "Add") var add_table_button: Callable = _ui_add_table
@export_tool_button("Add Kitchen Sink", "Add") var add_sink_button: Callable = _ui_add_sink
@export_tool_button("Add Pot", "Add") var add_pot_button: Callable = _ui_add_pot
@export_tool_button("Add Futon", "Add") var add_futon_button: Callable = _ui_add_futon
@export_tool_button("Load Player Interior (engawa_cottage_kitchen)", "History") var load_player_button: Callable = _ui_load_player
@export_tool_button("Load Neighbour Interior (next_door + futon)", "History") var load_neighbour_button: Callable = _ui_load_neighbour
@export_tool_button("Clear Furniture", "Remove") var clear_furniture_button: Callable = _ui_clear_furniture

# --- Furniture item inspector (same script, child of a cottage) -------------

@export_group("Furniture item")
@export_enum("Bed", "Table", "Kitchen sink", "Pot", "Futon") var furniture_type := 0
## Leave empty to derive the ID from a matching node name (the type, or the
## type plus "_<number>"); other names fall back to the type. Duplicate IDs
## are made unique in room(). Set explicitly for a custom ID.
@export_placeholder("Auto from node name / type")
var object_id := ""
## Cell offset from the furniture's top-left cell. (-1, -1) chooses a free
## adjacent cell automatically. Other values are kept if they are valid, with
## an automatic fallback and an editor warning otherwise.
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
	set_process(Engine.is_editor_hint() and not _is_furniture_item())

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
	])
	for item in _furniture_children():
		parts.append("%s|%s|%s|%s|%s" % [
			item.name, str(item.get("furniture_type")), str(item.get("object_id")),
			str(item.get("interaction_offset")), str(item.position),
		])
	return "~".join(parts)

# --- Public data contract ---------------------------------------------------

## Top-left cell of the 10 x 8 footprint in Town's editor grid.
func origin_cell() -> Vector2i:
	return Vector2i(roundi(position.x / float(CELL)), roundi(position.y / float(CELL)))

func resolved_room_id() -> String:
	var explicit := room_id.strip_edges()
	if not explicit.is_empty():
		return explicit
	var slug := _slugify(String(name))
	return slug if not slug.is_empty() else "room"

## { "roomId": String, "origin": { "x": int, "y": int } }
func site() -> Dictionary:
	var origin := origin_cell()
	return {"roomId": resolved_room_id(), "origin": {"x": origin.x, "y": origin.y}}

func facade() -> String:
	return "neighbour" if int(roof) == ROOF_RED else "cottage"

func facade_texture() -> Texture2D:
	if facade_art != null:
		return facade_art
	return NEIGHBOUR_TEXTURE if int(roof) == ROOF_RED else COTTAGE_TEXTURE

## { "id": String, "width": 8, "height": 6, "objects": [...] }.
## Always valid for rooms.json: duplicate IDs are suffixed, and furniture that
## falls outside the room, overlaps an earlier piece, or has no free interaction
## cell is left out (with an editor warning) rather than emitting invalid data.
func room() -> Dictionary:
	var layout := _build_layout()
	return {
		"id": resolved_room_id(),
		"width": ROOM_WIDTH,
		"height": ROOM_HEIGHT,
		"objects": layout["objects"],
	}

## Human-readable issues behind room()'s filtering, for editor warnings/tests.
func room_warnings() -> PackedStringArray:
	return _build_layout()["warnings"]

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
	_after_direct_change()
	return true

## Script/test helper for adding one item directly. In the editor prefer the
## Inspector's Add buttons so Ctrl+Z covers the change.
func add_furniture(kind: String, cell: Vector2i, explicit_id := "", offset := Vector2i(-1, -1)) -> Node2D:
	if _is_furniture_item():
		return null
	var canonical := _canonical_kind(kind)
	if canonical.is_empty():
		push_error("Cottage.add_furniture: unknown furniture kind '%s'." % kind)
		return null
	var item := _make_furniture_node(canonical, cell, explicit_id, offset, "")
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

func _make_furniture_node(kind: String, cell: Vector2i, explicit_id := "", offset := Vector2i(-1, -1), node_name := "") -> Node2D:
	var item := Node2D.new()
	item.set_script(get_script())
	item.name = node_name if not node_name.is_empty() else _next_furniture_name(kind)
	item.set("furniture_type", _kind_index(kind))
	item.set("object_id", explicit_id)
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
			used_ports.append(record["port"])
	var fallback := Vector2i(-1, -1)
	for y in range(0, ROOM_HEIGHT - height + 1):
		for x in range(0, ROOM_WIDTH - width + 1):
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
		records.append({
			"node": item,
			"kind": kind,
			"cell": _item_cell(item, kind),
			"width": int(def["width"]),
			"height": int(def["height"]),
			"offset": item.get("interaction_offset") as Vector2i,
			"base_id": _base_object_id(item, kind),
			"id": "",
			"exported": false,
			"port": Vector2i(-1, -1),
			"port_custom": false,
			"port_fallback": false,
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
	# visible in the preview with a red outline and a warning.
	var accepted: Array[Dictionary] = []
	for record in records:
		var cell: Vector2i = record["cell"]
		var width: int = record["width"]
		var height: int = record["height"]
		var reason := ""
		if not _footprint_in_room(cell, width, height):
			reason = "is outside the %d x %d floor" % [ROOM_WIDTH, ROOM_HEIGHT]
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
	var used_ports := {}
	for record in accepted:
		var offset: Vector2i = record["offset"]
		var port := Vector2i(-1, -1)
		if offset != Vector2i(-1, -1):
			var candidate: Vector2i = record["cell"] + offset
			var closest := offset.clamp(Vector2i.ZERO, Vector2i(record["width"] - 1, record["height"] - 1))
			if (offset - closest).length_squared() == 1 and _port_is_free(candidate, accepted, used_ports):
				port = candidate
				record["port_custom"] = true
			else:
				record["port_fallback"] = true
				warnings.append("Furniture '%s' needs a free adjacent floor cell; room() uses an automatic point instead." % record["id"])
		if port.x < 0:
			port = _auto_port(record, accepted, used_ports)
		if port.x < 0:
			record["exported"] = false
			warnings.append("Furniture '%s' has no free cell for an interaction point and is left out of room() until space is freed." % record["id"])
			continue
		record["port"] = port
		used_ports[port] = true

	var objects: Array[Dictionary] = []
	for record in records:
		if not bool(record["exported"]):
			continue
		var cell: Vector2i = record["cell"]
		var port: Vector2i = record["port"]
		objects.append({
			"id": String(record["id"]),
			"position": {"x": cell.x, "y": cell.y},
			"interactionPoint": {"x": port.x, "y": port.y},
			"width": int(record["width"]),
			"height": int(record["height"]),
		})
	return {"records": records, "objects": objects, "warnings": warnings}

func _footprint_in_room(cell: Vector2i, width: int, height: int) -> bool:
	return cell.x >= 0 and cell.y >= 0 and cell.x + width <= ROOM_WIDTH and cell.y + height <= ROOM_HEIGHT

func _rects_overlap(a: Vector2i, aw: int, ah: int, b: Vector2i, bw: int, bh: int) -> bool:
	return a.x < b.x + bw and a.x + aw > b.x and a.y < b.y + bh and a.y + ah > b.y

func _point_in_rect(point: Vector2i, cell: Vector2i, width: int, height: int) -> bool:
	return point.x >= cell.x and point.x < cell.x + width and point.y >= cell.y and point.y < cell.y + height

func _port_is_free(point: Vector2i, accepted: Array[Dictionary], used_ports: Dictionary) -> bool:
	if point.x < 0 or point.y < 0 or point.x >= ROOM_WIDTH or point.y >= ROOM_HEIGHT:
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

# --- Editor preview drawing (never called for gameplay) ---------------------

func _base_depth() -> int:
	return clampi((origin_cell().y + FOOTPRINT_SIZE.y) * 4, 0, 4095)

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
		draw_texture_rect(texture, Rect2(Vector2(-16.0, -32.0), Vector2(texture.get_size()) * 2.0), false)
		return
	draw_texture_rect(INSIDE_TEXTURE, Rect2(Vector2.ZERO, Vector2(INSIDE_TEXTURE.get_size()) * 2.0), false)
	var floor_position := Vector2(FLOOR_ORIGIN) * float(CELL)
	var floor_size := Vector2(ROOM_WIDTH, ROOM_HEIGHT) * float(CELL)
	var grid_color := Color(1.0, 0.94, 0.82, 0.15)
	for x in range(1, ROOM_WIDTH):
		var px := floor_position.x + x * CELL
		draw_line(Vector2(px, floor_position.y), Vector2(px, floor_position.y + floor_size.y), grid_color, 1.0)
	for y in range(1, ROOM_HEIGHT):
		var py := floor_position.y + y * CELL
		draw_line(Vector2(floor_position.x, py), Vector2(floor_position.x + floor_size.x, py), grid_color, 1.0)
	draw_rect(Rect2(floor_position, floor_size), Color(1.0, 0.9, 0.66, 0.4), false, 1.0)
	draw_rect(Rect2(Vector2.ZERO, Vector2(FOOTPRINT_SIZE) * float(CELL)), Color("#3fc7b3"), false, 2.0)

func _texture_for_kind(kind: String) -> Texture2D:
	match kind:
		"bed": return BED_TEXTURE
		"table": return TABLE_TEXTURE
		"kitchen_sink": return SINK_TEXTURE
		"pot": return POT_TEXTURE
		"futon":
			if _futon_texture == null and ResourceLoader.exists(FUTON_PATH):
				_futon_texture = load(FUTON_PATH) as Texture2D
			return _futon_texture if _futon_texture != null else BED_TEXTURE
	return null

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
	var texture := _texture_for_kind(String(record["kind"]))
	if texture != null:
		var draw_size := Vector2(texture.get_size()) * 2.0
		# Bottom-aligned like the runtime furniture sprites (pot is 8 px taller
		# than its cell; a futon falls back to the 2 x 3 bed until futon.png exists).
		draw_texture_rect(texture, Rect2(Vector2(0.0, footprint_px.y - draw_size.y), draw_size), false)
	var exported: bool = bool(record["exported"])
	var fallback: bool = bool(record["port_fallback"])
	var border := Color("#4fd6c2")
	if not exported:
		border = Color("#ff5d73")
	elif fallback:
		border = Color("#ffb347")
	draw_rect(Rect2(Vector2.ZERO, footprint_px), border, false, 2.0)
	if not exported:
		return
	var port: Vector2i = record["port"]
	var cell: Vector2i = record["cell"]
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
	var map_size := _parent_map_size()
	if get_parent() != null and get_parent().has_method("_measure"):
		var bounds: Dictionary = get_parent()._measure()
		if bounds.ok and not Rect2i(bounds.origin, bounds.size).encloses(Rect2i(origin, FOOTPRINT_SIZE)):
			warnings.append("Paint the ground under the entire cottage and doorstep.")
	elif map_size.x > 0 and map_size.y > 0:
		var fits := origin.x >= 0 and origin.y >= 0 and origin.x + FOOTPRINT_SIZE.x <= map_size.x and origin.y + FOOTPRINT_SIZE.y <= map_size.y
		if not fits:
			warnings.append("The 10 x 8 footprint at %s extends outside Town's Map Size %s." % [origin, map_size])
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
		push_warning("No free %s footprint fits on the 8 x 6 floor; the new item starts at (0, 0)." % FURNITURE[kind]["title"])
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
	undo.add_undo_property(self, "preview_interior", preview_interior)
	undo.add_undo_property(self, "roof", roof)
	undo.add_undo_property(self, "room_id", room_id)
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
