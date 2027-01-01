@tool
extends Node2D
## A reusable town destination: a named patch of cells residents may walk to.
##
## Editor use:
##   * Add Destination as a direct child of Town and move it natively; its
##     position snaps to 32 px cells. The node sits on the area's top-left cell.
##   * Area Size is in cells and extends right and down from the node.
##   * Arrival Offsets are cells relative to the node where residents stand once
##     they arrive. Keep at least one inside the area and on painted ground.
##   * The tinted area, label and arrival dots are drawn only in the editor.
##     Nothing is drawn, polled or warned about while the game runs.
##
## Data contract (safe at runtime and during export):
##   entries(town, origin) -> Array of
##     { id, name, kind, arrivals: [{x, y}], activities: [String],
##       public: bool, familiar: bool }
##   built from the direct children of town, with arrival cells moved from
##   editor cells into Town's normalized snapshot coordinates by subtracting
##   origin. Destinations that cannot be valid are left out; the editor warns
##   about every reason.

const CELL := 32
const KINDS := ["garden", "shore", "park", "woodland", "viewpoint", "public", "supermarket", "church", "restaurant", "bar", "other"]
const ACTIVITIES := ["rest", "read", "watch", "walk", "sit"]
const MIN_AREA := 1
const MAX_AREA := 512
const MAX_ARRIVALS := 32
const DEFAULT_AREA_SIZE := Vector2i(4, 3)
const DEFAULT_ARRIVAL := Vector2i(1, 1)
const EDITOR_Z := 4090
const WARN_COLOR := Color("#ffb347")
const BAD_COLOR := Color("#ff5d73")
const KIND_COLORS := {
	"garden": Color("#7fd88f"),
	"shore": Color("#5cc8ff"),
	"park": Color("#b8e36b"),
	"woodland": Color("#4fc08d"),
	"viewpoint": Color("#ffc857"),
	"public": Color("#ff9b7b"),
	"supermarket": Color("#f7a35c"),
	"church": Color("#d6c2ff"),
	"restaurant": Color("#ff8f9c"),
	"bar": Color("#d98cff"),
	"other": Color("#a8b3c7"),
}

@export_group("Destination")
## Stable ID used in the town snapshot. Leave empty to derive one from the
## node name (Tide Garden -> tide_garden).
@export_placeholder("Auto from node name")
var destination_id := "":
	set(value):
		destination_id = value
		_touch_editor()
## Name shown to residents and written to the snapshot. Leave empty to use the
## ID with underscores replaced by spaces.
@export_placeholder("Auto from ID")
var display_name := "":
	set(value):
		display_name = value
		_touch_editor()
## What kind of place this is. Picks the editor overlay colour and how residents
## weigh the place (shore, garden, park, woodland, viewpoint, public and the
## public building kinds are understood by the simulation).
@export_enum("garden", "shore", "park", "woodland", "viewpoint", "public", "supermarket", "church", "restaurant", "bar", "other") var kind := 0:
	set(value):
		kind = clampi(int(value), 0, KINDS.size() - 1)
		_touch_editor()
## Footprint in cells, extending right and down from this node (1..512 each).
@export var area_size := DEFAULT_AREA_SIZE:
	set(value):
		area_size = Vector2i(clampi(int(value.x), MIN_AREA, MAX_AREA), clampi(int(value.y), MIN_AREA, MAX_AREA))
		_touch_editor()
## Cells relative to the node where residents may arrive. Up to 32 in-area,
## on-ground offsets are exported; extras are ignored with a warning.
@export var arrival_offsets: Array[Vector2i] = [Vector2i(1, 1)]:
	set(value):
		arrival_offsets = value
		_touch_editor()
## Whether residents may choose this place at all. Private destinations are
## still exported, but residents never advertise or visit them on their own.
@export var is_public := true:
	set(value):
		is_public = value
		_touch_editor()
## Whether residents already know this place. An unfamiliar public place becomes
## known once a resident walks near one of its arrival points.
@export var familiar := true:
	set(value):
		familiar = value
		_touch_editor()
## Activities offered here. Choose from rest, read, watch, walk and sit.
## Unknown or repeated entries are ignored with a warning.
@export_enum("rest", "read", "watch", "walk", "sit") var activities: PackedStringArray = PackedStringArray(["rest", "walk"]):
	set(value):
		activities = value
		_touch_editor()

var _last_signature := ""

# --- Lifecycle --------------------------------------------------------------

func _enter_tree() -> void:
	set_process(Engine.is_editor_hint())

func _ready() -> void:
	if not Engine.is_editor_hint():
		set_process(false)
		# Undo an editor overlay depth that happened to be saved with the scene.
		set_z_index(0)
		return
	set_z_index(EDITOR_Z)
	set_position(_snap_vector(position))
	_last_signature = _signature()
	queue_redraw()
	update_configuration_warnings()

## Intercept outside writes to position (Inspector, native drag, UndoRedo) so
## the node lands on a 32 px cell. The native setter avoids recursion and keeps
## Godot's own undo valid.
func _set(property: StringName, value: Variant) -> bool:
	if property == &"position" and value is Vector2:
		set_position(_snap_vector(value as Vector2))
		if Engine.is_editor_hint() and is_inside_tree():
			_touch_editor()
		return true
	return false

func _snap_vector(value: Vector2) -> Vector2:
	return Vector2(roundi(value.x / float(CELL)) * CELL, roundi(value.y / float(CELL)) * CELL)

func _process(_delta: float) -> void:
	if not Engine.is_editor_hint() or not is_inside_tree():
		return
	# Godot's 2D viewport drag uses native position writes that bypass _set.
	# Catch them on the next frame so dragging, nudging and redo still land on
	# cells, and notice node renames or sibling changes that affect the overlay.
	var snapped := _snap_vector(position)
	if snapped != position:
		set_position(snapped)
	var signature := _signature()
	if signature != _last_signature:
		_last_signature = signature
		queue_redraw()
		update_configuration_warnings()

func _touch_editor() -> void:
	if Engine.is_editor_hint() and is_inside_tree():
		_last_signature = _signature()
		queue_redraw()
		update_configuration_warnings()

func _signature() -> String:
	var parts := PackedStringArray([
		String(name), str(position), destination_id, display_name, str(kind), str(area_size),
		str(arrival_offsets), str(is_public), str(familiar), str(activities),
	])
	var parent := get_parent()
	if parent != null:
		for sibling in parent.get_children():
			if sibling.has_method("resolved_id") and sibling.has_method("export_entry"):
				parts.append("destination|%s|%s" % [sibling.name, sibling.call("resolved_id")])
			elif sibling.has_method("site") and sibling.has_method("room"):
				parts.append("building|%s|%s" % [sibling.name, str(sibling.call("site"))])
	return "~".join(parts)

# --- Data contract ----------------------------------------------------------

## Top-left cell of the area in Town editor cells.
func origin_cell() -> Vector2i:
	return Vector2i(roundi(position.x / float(CELL)), roundi(position.y / float(CELL)))

## Explicit Destination ID, or a snake_case ID derived from the node name.
func resolved_id() -> String:
	var explicit := destination_id.strip_edges()
	if not explicit.is_empty():
		return explicit
	return _slugify(String(name))

## Explicit Display Name, or the ID with underscores replaced by spaces.
func resolved_name() -> String:
	var explicit := display_name.strip_edges()
	if not explicit.is_empty():
		return explicit
	return resolved_id().replace("_", " ")

## Exported kind string; always one of KINDS.
func kind_name() -> String:
	return KINDS[clampi(int(kind), 0, KINDS.size() - 1)]

func kind_color() -> Color:
	return KIND_COLORS.get(kind_name(), KIND_COLORS["other"])

## Snapshot entry in Town coordinates, rebased by subtracting town_origin.
## Returns {} when the destination has to be left out. town_context may be
## passed by entries() so the town is measured only once per snapshot.
func export_entry(town_origin: Vector2i, town_context: Dictionary = {}) -> Dictionary:
	var context := town_context if not town_context.is_empty() else _town_context(get_parent())
	var analysis := _analyze(town_origin, context)
	if not bool(analysis["ok"]):
		return {}
	return analysis["entry"]

## Collects destination children of town, in tree order, as snapshot entries.
## Arrival cells are absolute editor cells plus their offset, then rebased by
## subtracting origin. Negative editor cells work like any others.
static func entries(town: Node, origin: Vector2i) -> Array:
	var result := []
	if town == null or not is_instance_valid(town):
		return result
	var context := _town_context(town)
	# Don't let a public marker accidentally refer to private seats in a home.
	var claimed := {"__outdoors": true}
	for child in town.get_children():
		if not (child.has_method("site") and child.has_method("room")):
			continue
		var site: Dictionary = child.call("site")
		var room_id := String(site.get("roomId", ""))
		if not room_id.is_empty():
			claimed[room_id] = true
	for child in town.get_children():
		if not (child.has_method("resolved_id") and child.has_method("export_entry")):
			continue
		# The first node claiming an ID owns it; later duplicates and IDs held by
		# a public building are left out, matching the editor warnings.
		var id := String(child.call("resolved_id"))
		if id.is_empty() or claimed.has(id):
			continue
		claimed[id] = true
		var entry: Dictionary = child.call("export_entry", origin, context)
		if not entry.is_empty():
			result.append(entry)
	return result

## Town grid used for warnings and bounds checks. "paint" is Town's measured
## painted canvas; "map" is its Map Size; "" means the parent is not a town.
static func _town_context(town: Node) -> Dictionary:
	if town != null and is_instance_valid(town):
		if town.has_method("_measure"):
			var measured: Dictionary = town.call("_measure")
			if bool(measured.get("ok", false)):
				return {"bounds": Rect2i(measured["origin"], measured["size"]), "source": "paint"}
		for property in town.get_property_list():
			if String(property.get("name", "")) == "map_size":
				var value: Variant = town.get("map_size")
				if value is Vector2i and (value as Vector2i).x > 0 and (value as Vector2i).y > 0:
					return {"bounds": Rect2i(Vector2i.ZERO, value as Vector2i), "source": "map"}
	return {"bounds": Rect2i(), "source": ""}

## Shared by entries() and editor warnings: keeps only activities and arrival
## points the simulation accepts, and explains every dropped value.
func _analyze(town_origin: Vector2i, context: Dictionary) -> Dictionary:
	var warnings := PackedStringArray()
	var id := resolved_id()
	var display := resolved_name()
	var cell := origin_cell()
	var area := area_size
	var bounds: Rect2i = context.get("bounds", Rect2i())
	var source := String(context.get("source", ""))

	var kept_activities := []
	var seen_activities := {}
	for raw in activities:
		var activity := String(raw).strip_edges()
		if not ACTIVITIES.has(activity):
			warnings.append("Activity '%s' is not one of rest, read, watch, walk or sit and is ignored." % activity)
		elif seen_activities.has(activity):
			warnings.append("Activity '%s' is listed more than once; the duplicate is ignored." % activity)
		else:
			seen_activities[activity] = true
			kept_activities.append(activity)
	if kept_activities.is_empty():
		warnings.append("Add at least one activity from rest, read, watch, walk or sit. The destination is left out of the snapshot until then.")

	var arrivals := []
	var seen_offsets := {}
	if arrival_offsets.is_empty():
		warnings.append("Add at least one arrival offset (1 to %d). The destination is left out of the snapshot until then." % MAX_ARRIVALS)
	for offset: Vector2i in arrival_offsets:
		if offset.x < 0 or offset.y < 0 or offset.x >= area.x or offset.y >= area.y:
			warnings.append("Arrival offset (%d, %d) is outside the %d x %d area and is ignored." % [offset.x, offset.y, area.x, area.y])
			continue
		if seen_offsets.has(offset):
			warnings.append("Arrival offset (%d, %d) is listed more than once; the duplicate is ignored." % [offset.x, offset.y])
			continue
		seen_offsets[offset] = true
		var absolute := cell + offset
		if bounds.has_area() and not bounds.has_point(absolute):
			if source == "paint":
				warnings.append("Arrival at cell (%d, %d) is outside Town's painted bounds and is ignored." % [absolute.x, absolute.y])
			else:
				warnings.append("Arrival at cell (%d, %d) is outside Town's Map Size %s and is ignored." % [absolute.x, absolute.y, bounds.size])
			continue
		var rebased := absolute - town_origin
		var fits := rebased.x >= 0 and rebased.y >= 0
		if fits and bounds.has_area():
			fits = rebased.x < bounds.size.x and rebased.y < bounds.size.y
		if not fits:
			warnings.append("Arrival at cell (%d, %d) lands at snapshot cell (%d, %d), outside the town grid, and is ignored." % [absolute.x, absolute.y, rebased.x, rebased.y])
			continue
		if arrivals.size() >= MAX_ARRIVALS:
			warnings.append("Town destinations allow at most %d arrival offsets. The extra offsets are ignored." % MAX_ARRIVALS)
			break
		arrivals.append({"x": rebased.x, "y": rebased.y})
	if arrivals.is_empty() and not arrival_offsets.is_empty():
		warnings.append("No usable arrival point remains. The destination is left out of the snapshot until one is fixed.")

	if id.is_empty():
		warnings.append("Set Destination ID: this node name cannot produce an automatically generated ID. The destination is left out of the snapshot until then.")

	var ok := not id.is_empty() and not display.is_empty() and not kept_activities.is_empty() and not arrivals.is_empty()
	var entry := {
		"id": id,
		"name": display,
		"kind": kind_name(),
		"arrivals": arrivals,
		"activities": kept_activities,
		"public": bool(is_public),
		"familiar": bool(familiar),
	}
	return {"ok": ok, "entry": entry, "warnings": warnings}

# --- Editor warnings --------------------------------------------------------

func _get_configuration_warnings() -> PackedStringArray:
	if not Engine.is_editor_hint() or not is_inside_tree():
		return PackedStringArray()
	return editor_warnings()

## Every authoring problem with this destination, in a stable order. Called by
## the Inspector in the editor and directly by tests.
func editor_warnings() -> PackedStringArray:
	var warnings := PackedStringArray()
	var parent := get_parent()
	if parent == null:
		warnings.append("Place this Destination directly under Town so it is included in the town snapshot.")
	else:
		var ancestor := parent
		while ancestor != null and String(ancestor.name) != "Town":
			ancestor = ancestor.get_parent()
		if ancestor != null and ancestor != parent:
			warnings.append("This destination is nested inside '%s'. Keep it as a direct child of Town so it is included in the town snapshot." % parent.name)

	var context := _town_context(parent)
	var bounds: Rect2i = context["bounds"]
	var cell := origin_cell()
	var area := area_size
	if bounds.has_area() and not bounds.encloses(Rect2i(cell, area)):
		if String(context["source"]) == "paint":
			warnings.append("The %d x %d destination area at cell (%d, %d) extends outside Town's painted bounds. Paint ground under the whole area or shrink Area Size." % [area.x, area.y, cell.x, cell.y])
		else:
			warnings.append("The %d x %d destination area at cell (%d, %d) extends outside Town's Map Size %s." % [area.x, area.y, cell.x, cell.y, bounds.size])

	if parent != null:
		var id := resolved_id()
		if not id.is_empty():
			var earlier_destination := ""
			var building := ""
			if id == "__outdoors": warnings.append("Destination ID '__outdoors' is reserved. Choose another ID.")
			var passed_self := false
			for sibling in parent.get_children():
				if sibling == self:
					passed_self = true
					continue
				if sibling.has_method("resolved_id") and sibling.has_method("export_entry"):
					if not passed_self and earlier_destination.is_empty() and String(sibling.call("resolved_id")) == id:
						earlier_destination = String(sibling.name)
				elif sibling.has_method("site") and sibling.has_method("room"):
					if not building.is_empty():
						continue
					var other_site: Dictionary = sibling.call("site")
					if String(other_site.get("roomId", "")) == id:
						building = String(sibling.name)
			if not building.is_empty():
				warnings.append("Destination ID '%s' is already used by building '%s'. Choose another ID; this destination is left out of the snapshot." % [id, building])
			elif not earlier_destination.is_empty():
				warnings.append("Destination ID '%s' is also used by earlier sibling destination '%s'. Rename one of them; this destination is left out of the snapshot." % [id, earlier_destination])

	var town_origin := bounds.position if String(context["source"]) == "paint" else Vector2i.ZERO
	warnings.append_array(_analyze(town_origin, context)["warnings"])
	return warnings

# --- Editor overlay (never drawn while the game runs) -----------------------

func _draw() -> void:
	if not Engine.is_editor_hint():
		return
	var cells := area_size
	var area := Vector2(cells) * float(CELL)
	var tint := kind_color()
	var dark := Color(0.05, 0.06, 0.09, 0.82)
	# Translucent fill and a faint cell grid for readable areas.
	draw_rect(Rect2(Vector2.ZERO, area), Color(tint.r, tint.g, tint.b, 0.16), true)
	if cells.x + cells.y <= 40:
		var grid := Color(tint.r, tint.g, tint.b, 0.20)
		for x in range(1, cells.x):
			draw_line(Vector2(x * CELL, 0.0), Vector2(x * CELL, area.y), grid, 1.0)
		for y in range(1, cells.y):
			draw_line(Vector2(0.0, y * CELL), Vector2(area.x, y * CELL), grid, 1.0)
	# Dark halo under the tinted border keeps the bounds readable on any art.
	draw_rect(Rect2(Vector2(-2.0, -2.0), area + Vector2(4.0, 4.0)), Color(0.05, 0.06, 0.09, 0.5), false, 4.0)
	draw_rect(Rect2(Vector2.ZERO, area), tint, false, 2.0)

	# Arrival dots: tinted when usable, amber when off Town's grid, red X when
	# the offset does not even fall inside the area.
	var context := _town_context(get_parent())
	var bounds: Rect2i = context["bounds"]
	var cell := origin_cell()
	for offset: Vector2i in arrival_offsets:
		var center := Vector2(offset) * float(CELL) + Vector2(CELL * 0.5, CELL * 0.5)
		var inside := offset.x >= 0 and offset.y >= 0 and offset.x < cells.x and offset.y < cells.y
		if inside and (not bounds.has_area() or bounds.has_point(cell + offset)):
			draw_circle(center, 10.0, Color(0.05, 0.06, 0.09, 0.9))
			draw_circle(center, 7.5, tint)
			draw_circle(center, 2.5, Color(0.05, 0.06, 0.09, 0.95))
		elif inside:
			draw_circle(center, 10.0, Color(0.05, 0.06, 0.09, 0.9))
			draw_circle(center, 7.5, WARN_COLOR)
			draw_circle(center, 2.5, Color(0.05, 0.06, 0.09, 0.95))
		else:
			draw_circle(center, 9.0, Color(0.05, 0.06, 0.09, 0.9))
			draw_arc(center, 7.0, 0.0, TAU, 20, BAD_COLOR, 2.5, true)
			draw_line(center + Vector2(-3.5, -3.5), center + Vector2(3.5, 3.5), BAD_COLOR, 2.0, true)
			draw_line(center + Vector2(-3.5, 3.5), center + Vector2(3.5, -3.5), BAD_COLOR, 2.0, true)

	_draw_label(tint, dark)

func _draw_label(tint: Color, dark: Color) -> void:
	var font := ThemeDB.fallback_font
	if font == null:
		return
	var title := resolved_name()
	if title.is_empty():
		title = "Destination"
	var subtitle := "%s  ·  %d × %d" % [kind_name(), area_size.x, area_size.y]
	if not is_public:
		subtitle += "  ·  private"
	var title_size := font.get_string_size(title, HORIZONTAL_ALIGNMENT_LEFT, -1, 14)
	var subtitle_size := font.get_string_size(subtitle, HORIZONTAL_ALIGNMENT_LEFT, -1, 11)
	var title_height := font.get_height(14)
	var subtitle_height := font.get_height(11)
	var pad := Vector2(9.0, 4.0)
	var accent := 3.0
	var box_size := Vector2(maxf(title_size.x, subtitle_size.x) + pad.x * 2.0 + accent, title_height + subtitle_height + pad.y * 2.0)
	# The pill floats just above the top-left corner so it never hides an
	# arrival dot at offset (0, 0).
	var origin := Vector2(0.0, -box_size.y - 3.0)
	var box := Rect2(origin, box_size)
	draw_rect(box, dark, true)
	draw_rect(Rect2(origin, Vector2(accent, box_size.y)), tint, true)
	draw_rect(box, Color(tint.r, tint.g, tint.b, 0.6), false, 1.0)
	draw_string(font, origin + Vector2(accent + pad.x, pad.y + font.get_ascent(14)), title, HORIZONTAL_ALIGNMENT_LEFT, -1, 14, Color(0.96, 0.97, 0.99, 0.96))
	draw_string(font, origin + Vector2(accent + pad.x, pad.y + title_height + font.get_ascent(11)), subtitle, HORIZONTAL_ALIGNMENT_LEFT, -1, 11, Color(tint.r, tint.g, tint.b, 0.95))

# --- Helpers ----------------------------------------------------------------

## Snake-cased node name IDs: "Tide Garden" -> "tide_garden", "Garden2" -> "garden_2".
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
	# Godot duplicates nodes as "Garden2". Turn a trailing number into "_2".
	var digit_start := out.length()
	while digit_start > 0 and out.unicode_at(digit_start - 1) >= 48 and out.unicode_at(digit_start - 1) <= 57:
		digit_start -= 1
	if digit_start > 0 and digit_start < out.length() and out.unicode_at(digit_start - 1) != 95:
		out = out.substr(0, digit_start) + "_" + out.substr(digit_start)
	return out
