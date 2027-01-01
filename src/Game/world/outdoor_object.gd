@tool
extends Node2D
## Outdoor functional object, kept as a direct child of Town.
##
## Editor use:
##   * Place outdoors on Town's grid. Position snaps to 32 px cells and is a
##     Town editor cell (not relative to a cottage shell).
##   * Furniture Type, Object ID, Facing, Object Label and Interaction Offset
##     match the indoor furniture item contract in cottage.gd.
##   * Facing is 0 south, 1 west, 2 north, 3 east. West and east swap the
##     footprint width and height.
##
## Data contract:
##   Town.snapshot()["outdoorObjects"] carries { id, position, interactionPoint,
##   width, height } plus "facing" only when nonzero and "label" only when
##   nonempty. A blocked automatic or painted interaction cell exports the
##   object's own cell as a placeholder instead of dropping the object.
##   This script deliberately has no site()/room()/facade(), so Town.cottages()
##   never treats an outdoor object as a cottage.

const CELL := 32
const CATALOG := preload("res://world/cottage.gd")
const KIND_ORDER := CATALOG.KIND_ORDER
const FURNITURE := CATALOG.FURNITURE
const FOUNTAIN_KIND := "fountain"
const AUTO_OFFSET := Vector2i(-1, -1)
const FACING_NAMES := ["South", "West", "North", "East"]
const OBJECT_ART := preload("res://world/object_art.gd")

@export_group("Outdoor object")
@export_enum("Bed", "Table", "Kitchen sink", "Pot", "Futon", "Partition", "Chair", "Bench", "Counter", "Cupboard", "Wardrobe", "Fountain") var furniture_type := 0:
	set(value):
		furniture_type = int(value)
		_touch_editor()
## Stable ID from the placement tool, prefixed with the template name. Leave
## empty to derive one from the node name / template.
@export_placeholder("Auto from node name / type")
var object_id := "":
	set(value):
		object_id = value
		_touch_editor()
## Direction the object faces: 0 south, 1 west, 2 north, 3 east.
@export_enum("South", "West", "North", "East") var facing := 0:
	set(value):
		facing = posmod(int(value), 4)
		_touch_editor()
## Optional readable label exported as "label" when nonempty.
@export var object_label := "":
	set(value):
		object_label = value
		_touch_editor()
## Cell offset from the top-left cell. (-1, -1) chooses a free adjacent cell
## automatically; a painted offset takes precedence when it is usable.
@export var interaction_offset := Vector2i(-1, -1):
	set(value):
		interaction_offset = value
		_touch_editor()

var _last_signature := ""

# --- Lifecycle --------------------------------------------------------------

func _enter_tree() -> void:
	set_process(Engine.is_editor_hint())
	if not Engine.is_editor_hint():
		set_z_index(0)

func _ready() -> void:
	if not Engine.is_editor_hint():
		set_process(false)
		return
	set_position(_snap_vector(position))
	_last_signature = _signature()
	queue_redraw()

func _set(property: StringName, value: Variant) -> bool:
	if property == &"position" and value is Vector2:
		set_position(_snap_vector(value as Vector2))
		if Engine.is_editor_hint() and is_inside_tree():
			queue_redraw()
			update_configuration_warnings()
		return true
	return false

func _snap_vector(value: Vector2) -> Vector2:
	return Vector2(roundi(value.x / float(CELL)) * CELL, roundi(value.y / float(CELL)) * CELL)

func _process(_delta: float) -> void:
	if not Engine.is_editor_hint() or not is_inside_tree():
		return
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
	return "%s|%s|%s|%s|%s|%s|%s" % [
		String(name), str(position), str(furniture_type), str(object_id),
		str(facing), str(object_label), str(interaction_offset),
	]

# --- Shared object contract helpers ----------------------------------------

func _is_outdoor_object() -> bool:
	return true

func valid_kind_index() -> int:
	var index := int(furniture_type)
	if index < 0 or index >= KIND_ORDER.size():
		return 0
	return index

func kind_key() -> String:
	return KIND_ORDER[valid_kind_index()]

func facing_value() -> int:
	return posmod(int(facing), 4)

## Footprint in cells, with width and height swapped for west/east facing.
func rotated_size() -> Vector2i:
	var definition: Dictionary = FURNITURE[kind_key()]
	var size := Vector2i(int(definition["width"]), int(definition["height"]))
	return Vector2i(size.y, size.x) if facing_value() % 2 == 1 else size

## Top-left Town editor cell.
func grid_cell() -> Vector2i:
	return Vector2i(roundi(position.x / float(CELL)), roundi(position.y / float(CELL)))

func _texture_for_kind(kind: String, facing_arg := 0) -> Texture2D:
	var texture: Texture2D = OBJECT_ART.texture(kind, posmod(int(facing_arg), 4))
	if texture == null and kind == FOUNTAIN_KIND and ResourceLoader.exists("res://assets/original/seaside/fountain.png"):
		texture = load("res://assets/original/seaside/fountain.png") as Texture2D
	return texture

func preview_texture() -> Texture2D:
	return _texture_for_kind(kind_key(), facing_value())

# --- Editor preview and warnings -------------------------------------------

func _draw() -> void:
	if not Engine.is_editor_hint():
		return
	var size := rotated_size()
	var footprint_px := Vector2(size) * float(CELL)
	var texture := preview_texture()
	if texture != null:
		var draw_size := Vector2(texture.get_size()) * 2.0
		draw_texture_rect(texture, Rect2(Vector2(0.0, footprint_px.y - draw_size.y), draw_size), false)
	var parent := get_parent()
	var border := Color("#4fd6c2")
	if parent != null and parent.has_method("_outdoor_item_port_placeholder") and bool(parent.call("_outdoor_item_port_placeholder", self)):
		border = Color("#ffb347")
	draw_rect(Rect2(Vector2.ZERO, footprint_px), border, false, 2.0)

func _get_configuration_warnings() -> PackedStringArray:
	if not Engine.is_editor_hint() or not is_inside_tree():
		return PackedStringArray()
	return editor_warnings()

func editor_warnings() -> PackedStringArray:
	var warnings := PackedStringArray()
	var parent := get_parent()
	if parent == null or not parent.has_method("_outdoor_warnings_for"):
		warnings.append("Place this outdoor object directly under Town so it is included in the outdoor snapshot.")
	else:
		warnings.append_array(parent.call("_outdoor_warnings_for", self))
	if not scale.is_equal_approx(Vector2.ONE) or not is_zero_approx(rotation) or not is_zero_approx(skew):
		warnings.append("Outdoor object '%s' is rotated, skewed or scaled. Reset rotation/skew to 0 and scale to (1, 1); use Facing to turn it." % name)
	return warnings
