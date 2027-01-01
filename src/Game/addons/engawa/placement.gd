@tool
extends RefCounted
## Shared editor-side geometry, access preview and object identity.

const COTTAGE_PATH := "res://world/cottage.gd"
const ART_PATH := "res://world/object_art.gd"
const OUTDOOR_PATH := "res://world/outdoor_object.gd"
const CELL := 32
const AUTO_OFFSET := Vector2i(-1, -1)
const FLOOR_INSET := Vector2i.ONE
const CORE_REQUIRED := {
	"engawa_cottage_kitchen": ["table", "kitchen_sink", "bed"],
	"next_door": ["table", "kitchen_sink", "bed", "futon"],
	"third_cottage": ["table", "kitchen_sink", "bed", "futon"],
}

enum Verdict { VALID, ADVISORY, IMPOSSIBLE }

static var _cottage: Script
static var _art: Script


static func cottage_script() -> Script:
	if _cottage == null:
		_cottage = load(COTTAGE_PATH) as Script
	return _cottage


static func kind(type: int) -> String:
	return cottage_script().KIND_ORDER[type]


static func title(type: int) -> String:
	return cottage_script().FURNITURE[kind(type)].title


static func size(type: int, facing: int) -> Vector2i:
	var definition: Dictionary = cottage_script().FURNITURE[kind(type)]
	var base := Vector2i(definition.width, definition.height)
	return Vector2i(base.y, base.x) if facing % 2 != 0 else base


static func texture(type: int, facing: int) -> Texture2D:
	if _art == null:
		_art = load(ART_PATH) as Script
	if _art == null:
		return null
	return _art.texture(kind(type), facing)


static func art_rect(at: Vector2, dimensions: Vector2i, image: Texture2D, short_partition: bool) -> Rect2:
	var pixels := image.get_size() * 2.0
	if short_partition:
		pixels.y = CELL
	return Rect2(at + Vector2(0, dimensions.y * CELL - pixels.y), pixels)


static func snap(local: Vector2) -> Vector2i:
	return Vector2i((local / CELL).floor())


static func parent_at(town: Node2D, point: Vector2) -> Node2D:
	var houses: Array = town.cottages()
	houses.reverse()
	for house: Node2D in houses:
		if Rect2i(Vector2i.ZERO, house.footprint_size()).has_point(snap(house.to_local(point))):
			return house
	return town


static func items(town: Node2D, parent: Node2D) -> Array[Node2D]:
	if parent != town:
		return parent._furniture_children()
	var result: Array[Node2D] = []
	for child in town.get_children():
		if child is Node2D and child.get_script() != null and child.get_script().resource_path == OUTDOOR_PATH:
			result.append(child)
	return result


static func item_facing(item: Node2D) -> int:
	return posmod(int(item.facing), 4)


static func item_cell(item: Node2D) -> Vector2i:
	return Vector2i((item.position / CELL).round())


static func rotate_offset(offset: Vector2i, dimensions: Vector2i) -> Vector2i:
	return offset if offset == AUTO_OFFSET else Vector2i(dimensions.y - 1 - offset.y, offset.x)


static func id_for(town: Node2D, item: Node2D) -> String:
	var id: String = ids(town, item.get_parent()).get(item, kind(item.furniture_type))
	return id


static func ids(town: Node2D, parent: Node2D) -> Dictionary:
	var result := {}
	if parent != town:
		for record: Dictionary in parent._build_layout().records:
			result[record.node] = record.id
		return result
	for record: Dictionary in town._build_outdoor_layout().records:
		result[record.node] = record.id
	return result


static func next_id(town: Node2D, parent: Node2D, type: int) -> String:
	var taken := ids(town, parent).values()
	var base := kind(type)
	var id := base
	var suffix := 2
	while id in taken:
		id = "%s_%d" % [base, suffix]
		suffix += 1
	return id


static func removal_issue(town: Node2D, item: Node2D) -> String:
	var parent := item.get_parent()
	if parent == town:
		return ""
	var id := id_for(town, item)
	if id in CORE_REQUIRED.get(parent.resolved_room_id(), []):
		return "Keep '%s' in this home; the starting household uses that ID." % id
	for resident in parent.residents:
		if resident != null and resident.bed_id.strip_edges() == id:
			return "Keep '%s' here; it is assigned to %s." % [id, resident.display_name]
	if not parent.residents.is_empty() and id in ["table", "kitchen_sink"]:
		return "Keep '%s' here; this house has an authored household." % id
	return ""


static func evaluate(town: Node2D, parent: Node2D, area: Rect2i, type: int, offset: Vector2i, moving: Node2D = null, pending: Array[Dictionary] = []) -> Dictionary:
	var result := {"verdict": Verdict.VALID, "message": "", "access": {}, "unreachable": [], "entry": null}
	if moving != null and moving.get_parent() != parent:
		var issue := removal_issue(town, moving)
		if not issue.is_empty():
			return _impossible(result, issue)
		if id_for(town, moving) in ids(town, parent).values():
			return _impossible(result, "This destination already uses '%s'." % id_for(town, moving))
	if parent == town:
		return _outside(town, area, type, offset, moving, pending, result)
	return _inside(town, parent, area, type, offset, moving, pending, result)


static func _impossible(result: Dictionary, message: String) -> Dictionary:
	result.verdict = Verdict.IMPOSSIBLE
	result.message = message
	return result


static func _advise(result: Dictionary, message: String) -> void:
	if result.verdict == Verdict.VALID:
		result.verdict = Verdict.ADVISORY
		result.message = message


static func _inside(town: Node2D, house: Node2D, area: Rect2i, type: int, offset: Vector2i, moving: Node2D, pending: Array[Dictionary], result: Dictionary) -> Dictionary:
	var floor_area := Rect2i(FLOOR_INSET, house.floor_size())
	if not floor_area.encloses(area):
		return _impossible(result, "The whole footprint must fit inside the floor.")
	for item in items(town, house):
		if item != moving and area.intersects(Rect2i(item_cell(item), size(item.furniture_type, item_facing(item)))):
			return _impossible(result, "Overlaps %s." % item.name)

	var original: Dictionary = house._build_layout()
	var placement := {
		"node": moving, "id": id_for(town, moving) if moving != null else kind(type),
		"kind": kind(type), "cell": area.position - FLOOR_INSET, "width": area.size.x, "height": area.size.y,
		"offset": offset, "exported": true, "port": AUTO_OFFSET, "port_custom": false, "port_fallback": false,
	}
	var records: Array[Dictionary] = []
	var old_access := {}
	var inserted := false
	for old: Dictionary in original.records:
		if old.node == moving:
			records.append(placement)
			inserted = true
			continue
		# A footprint with no interaction point still participates in port assignment.
		var old_area := Rect2i(old.cell + FLOOR_INSET, Vector2i(old.width, old.height))
		if not floor_area.encloses(old_area):
			continue
		var overlaps_previous := false
		for accepted in records:
			if Rect2i(accepted.cell, Vector2i(accepted.width, accepted.height)).intersects(Rect2i(old.cell, old_area.size)):
				overlaps_previous = true
				break
		if overlaps_previous:
			continue
		if old.exported and old.kind != "partition":
			old_access[old.node] = old.port
		var record := old.duplicate()
		record.exported = true
		records.append(record)
	for addition in pending:
		if addition.parent == house:
			var item: Node2D = addition.item
			var footprint: Rect2i = addition.area
			records.append({
				"node": item, "id": item.object_id, "kind": kind(item.furniture_type),
				"cell": footprint.position - FLOOR_INSET, "width": footprint.size.x, "height": footprint.size.y,
				"offset": item.interaction_offset, "exported": true, "port": AUTO_OFFSET, "port_custom": false, "port_fallback": false,
			})
	if not inserted:
		records.append(placement)

	house._assign_ports_sequential(records)
	var entry: Vector2i = house.entrance_cell()
	result.entry = entry + FLOOR_INSET
	var free := _free_floor(house.floor_size(), records)
	var reached: Dictionary = house._reachable_cells(free, entry)
	if not reached.has(entry):
		_advise(result, "The entrance is blocked.")
	for record in records:
		if record.kind == "partition":
			continue
		if not record.exported:
			_advise(result, "No free interaction cell for '%s'." % record.id)
			continue
		var reachable := reached.has(record.port)
		result.access[record.port + FLOOR_INSET] = reachable
		if not reachable:
			_advise(result, "'%s' cannot be reached from the entrance." % record.id)
		elif record == placement and record.port_fallback:
			_advise(result, "The custom interaction cell is blocked; an automatic one will be used.")
		elif old_access.has(record.node) and old_access[record.node] != record.port:
			_advise(result, "The interaction cell for '%s' will move." % record.id)
	for cell: Vector2i in free:
		if not reached.has(cell):
			result.unreachable.append(cell + FLOOR_INSET)
	if not result.unreachable.is_empty():
		_advise(result, "Some floor cells are cut off from the entrance.")
	return result


static func _free_floor(dimensions: Vector2i, records: Array[Dictionary]) -> Dictionary:
	var free := {}
	for y in dimensions.y:
		for x in dimensions.x:
			free[Vector2i(x, y)] = true
	for record in records:
		for y in int(record.height):
			for x in int(record.width):
				free.erase(record.cell + Vector2i(x, y))
	return free


static func _outside(town: Node2D, area: Rect2i, type: int, offset: Vector2i, moving: Node2D, pending: Array[Dictionary], result: Dictionary) -> Dictionary:
	var blockers: Array[Rect2i] = []
	var entry_points: Array[Vector2i] = []
	var existing: Array[Dictionary] = []
	for house: Node2D in town.cottages():
		var origin: Vector2i = house.origin_cell()
		var dimensions: Vector2i = house.footprint_size()
		blockers.append(Rect2i(origin, dimensions))
		entry_points.append(origin + Vector2i(house.effective_entrance_x(), dimensions.y))
	for item in items(town, town):
		if item != moving:
			var footprint := Rect2i(item_cell(item), size(item.furniture_type, item_facing(item)))
			blockers.append(footprint)
			existing.append({"item": item, "area": footprint})
	for addition in pending:
		if addition.parent == town:
			blockers.append(addition.area)
			existing.append(addition)
	for blocker in blockers:
		if area.intersects(blocker):
			return _impossible(result, "Overlaps a building or another object.")
	for y in range(area.position.y, area.end.y):
		for x in range(area.position.x, area.end.x):
			var cell := Vector2i(x, y)
			var issue := _ground_issue(town, cell)
			if not issue.is_empty():
				return _impossible(result, issue)
			if cell == town.player_start or cell == town.aki_shore:
				return _impossible(result, "Keep the town's start and shore markers clear.")
			if cell in entry_points:
				_advise(result, "Keep the doorstep clear.")
	for entry in entry_points:
		if area.has_point(entry):
			result.entry = entry
			break
	var blocked_by_placement := blockers.duplicate()
	blocked_by_placement.append(area)
	for record in existing:
		var item: Node2D = record.item
		if kind(item.furniture_type) == "partition":
			continue
		var previous: Variant = _outdoor_port(town, record.area, item.interaction_offset, blockers, item.furniture_type)
		var next: Variant = _outdoor_port(town, record.area, item.interaction_offset, blocked_by_placement, item.furniture_type)
		if previous != null and next == null:
			result.access[previous] = false
			_advise(result, "'%s' will lose its interaction cell." % item.name)
		elif previous != next:
			result.access[next] = true
			_advise(result, "The interaction cell for '%s' will move." % item.name)
	if kind(type) != "partition":
		var port: Variant = _outdoor_port(town, area, offset, blockers, type)
		if port == null:
			_advise(result, "This object has no free adjacent interaction cell.")
		else:
			result.access[port] = true
			if offset != AUTO_OFFSET and port != area.position + offset:
				_advise(result, "The custom interaction cell is blocked; an automatic one will be used.")
	return result


static func _outdoor_port(town: Node2D, area: Rect2i, offset: Vector2i, blockers: Array[Rect2i], type: int) -> Variant:
	var candidates := _adjacent(area)
	if offset != AUTO_OFFSET and area.position + offset in candidates:
		if kind(type) in preload("res://world/object_art.gd").FRONT_ACCESS:
			candidates.clear()
		else:
			candidates.erase(area.position + offset)
		candidates.push_front(area.position + offset)
	for cell in candidates:
		if _ground_issue(town, cell).is_empty() and not blockers.any(func(rect: Rect2i): return rect.has_point(cell)):
			return cell
	return null


static func _adjacent(area: Rect2i) -> Array[Vector2i]:
	var result: Array[Vector2i] = []
	for x in range(area.position.x, area.end.x):
		result.append(Vector2i(x, area.end.y))
	for y in range(area.position.y, area.end.y):
		result.append(Vector2i(area.position.x - 1, y))
	for y in range(area.position.y, area.end.y):
		result.append(Vector2i(area.end.x, y))
	for x in range(area.position.x, area.end.x):
		result.append(Vector2i(x, area.position.y - 1))
	return result


static func _ground_issue(town: Node2D, cell: Vector2i) -> String:
	var ground: TileMapLayer = town.get_node("Ground")
	var garden: TileMapLayer = town.get_node("Garden")
	var material := ground.get_cell_atlas_coords(cell).x
	var plant := garden.get_cell_atlas_coords(cell).x
	if material < 0 and plant < 0 and not Rect2i(Vector2i.ZERO, town.map_size).has_point(cell):
		return "There is no painted ground here."
	if material == 3:
		return "Objects cannot be placed in water."
	if plant in [0, 1]:
		return "A tree or fence occupies this tile."
	return ""
