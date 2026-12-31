@tool
extends Node2D
## Paint Ground and Garden with Godot's normal TileMap tools. The extra layers
## have no scene owner: only the brush strokes are saved or undoable.

const CELL := 32
const GROUND := "GPSWRD"
const GARDEN := "TFBL"
const TERRAIN := preload("res://assets/original/seaside/terrain.png")
const PLANTS := preload("res://assets/original/seaside/garden.png")
const FENCE_SIDES := [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]
const CORNERS := [Vector2i(-1, -1), Vector2i.UP, Vector2i.LEFT, Vector2i.ZERO]

## In tiles. Unpainted cells inside this rectangle are grass.
@export var map_size := Vector2i(44, 28):
	set(value):
		map_size = value.clampi(1, 512)
		_schedule()
## Upper left corners, including the wall. Both cottages occupy 10 x 8 cells.
@export var blue_cottage := Vector2i(10, 4):
	set(value):
		blue_cottage = value
		_schedule()
@export var red_cottage := Vector2i(26, 4):
	set(value):
		red_cottage = value
		_schedule()
@export var player_start := Vector2i(14, 13):
	set(value):
		player_start = value
		_schedule()
@export var aki_shore := Vector2i(30, 22):
	set(value):
		aki_shore = value
		_schedule()

var _tiles: Array[TileMapLayer] = []
var _previous: Dictionary = {}
var _plants: Dictionary = {}
var _preview: Array[Sprite2D] = []
var _last_size := Vector2i.ZERO
var _scheduled := false
var _brush_data: Array[PackedByteArray] = []
var _until_check := 0.0

func _ready() -> void:
	if not has_node("Ground") or not has_node("Garden"):
		set_process(false)
		return
	var atlas := TileSetAtlasSource.new()
	atlas.texture = TERRAIN
	atlas.texture_region_size = Vector2i(16, 16)
	for row in 9:
		for column in (16 if row in [5, 6, 7] else 6):
			atlas.create_tile(Vector2i(column, row))
	var palette := TileSet.new()
	palette.tile_size = Vector2i(16, 16)
	palette.add_source(atlas, 0)
	for layer_name in ["Sand", "Meadow", "Trail", "Sea", "Paving", "Markings"]:
		var layer := TileMapLayer.new()
		layer.name = layer_name
		layer.tile_set = palette
		layer.scale = Vector2(2, 2)
		layer.z_index = -12 + _tiles.size()
		if _tiles.size() < 4:
			layer.position = Vector2(-16, -16)
		layer.collision_enabled = false
		layer.navigation_enabled = false
		add_child(layer)
		_tiles.append(layer)
	if Engine.is_editor_hint():
		for art in ["cottage", "neighbour", "traveller", "aki"]:
			var sprite := _sprite(load("res://assets/original/seaside/%s.png" % art))
			_preview.append(sprite)
	set_process(Engine.is_editor_hint())
	_refresh()

func _process(delta: float) -> void:
	# Godot 4.8 does not reliably emit TileMapLayer.changed on set_cell / undo.
	# Compare packed strokes at editor preview speed, never during gameplay.
	_until_check -= delta
	if _until_check > 0.0 or not has_node("Ground") or not has_node("Garden"):
		return
	_until_check = 0.08
	var current: Array[PackedByteArray] = [$Ground.tile_map_data, $Garden.tile_map_data]
	if _brush_data != current:
		_brush_data = current
		_schedule()

func _schedule() -> void:
	if is_node_ready() and not _scheduled:
		_scheduled = true
		_refresh.call_deferred()

func _sprite(texture: Texture2D) -> Sprite2D:
	var sprite := Sprite2D.new()
	sprite.texture = texture
	sprite.scale = Vector2(2, 2)
	sprite.centered = false
	add_child(sprite)
	return sprite

func _ground(p: Vector2i) -> int:
	# Clamp at the shore of the *map*, not the water. No false beach along edges.
	return maxi(0, $Ground.get_cell_atlas_coords(p.clamp(Vector2i.ZERO, map_size - Vector2i.ONE)).x)

func _variant(p: Vector2i, count: int) -> int:
	return posmod(hash(p), count)

func _transition(p: Vector2i) -> void:
	var grass := 0
	var path := 0
	var water := 0
	for i in 4:
		var kind := _ground(p + CORNERS[i])
		if kind != 2 and kind != 3:
			grass |= 1 << i
		if kind == 1:
			path |= 1 << i
		if kind == 3:
			water |= 1 << i
	var variant := _variant(p, 5)
	_tiles[0].set_cell(p, 0, Vector2i(2, variant))
	# Continue a trail under an adjacent hard tile so it meets the kerb.
	if path in [1, 2, 4, 8]:
		var index := [1, 2, 4, 8].find(path)
		for axis in [1, 2]:
			var neighbour := _ground(p + CORNERS[index ^ axis])
			if neighbour in [4, 5]:
				path |= 1 << (index ^ axis)
	var masks := [grass, path, water]
	for i in 3:
		var mask: int = masks[i]
		if mask == 0:
			_tiles[i + 1].erase_cell(p)
		else:
			var tile := Vector2i(mask, i + 5) if mask != 15 else Vector2i([0, 1, 3][i], variant)
			_tiles[i + 1].set_cell(p, 0, tile)

func _paving(p: Vector2i) -> void:
	_tiles[5].erase_cell(p)
	var kind := _ground(p)
	if kind < 4:
		_tiles[4].erase_cell(p)
		return
	_tiles[4].set_cell(p, 0, Vector2i(kind, _variant(p, 5)))
	if kind != 4:
		return
	# Only draw a centre stripe on a three-cell road, not through junctions.
	for axis in [Vector2i.DOWN, Vector2i.RIGHT]:
		var column := 0 if axis == Vector2i.DOWN else 3
		var a := _ground(p - axis) == 4
		var b := _ground(p + axis) == 4
		if a != b:
			_tiles[5].set_cell(p, 0, Vector2i(column + (2 if a else 0), 8))
			return
		if a and b and _ground(p - axis * 2) != 4 and _ground(p + axis * 2) != 4:
			_tiles[5].set_cell(p, 0, Vector2i(column + 1, 8))
			return

func _garden(p: Vector2i) -> void:
	var kind: int = $Garden.get_cell_atlas_coords(p).x
	if kind == -1 or not Rect2i(Vector2i.ZERO, map_size).has_point(p):
		if _plants.has(p):
			_plants[p].queue_free()
			_plants.erase(p)
		return
	if not _plants.has(p):
		_plants[p] = _sprite(PLANTS)
	var sprite: Sprite2D = _plants[p]
	var tile := Vector2i(_variant(p, 4), [0, 3, 1, 2][kind])
	if kind == 1:
		# Fence atlas: left/right select the column, up/down select the row.
		var mask := 0
		for i in 4:
			var next: Vector2i = p + FENCE_SIDES[i]
			if Rect2i(Vector2i.ZERO, map_size).has_point(next) and $Garden.get_cell_atlas_coords(next).x == 1:
				mask |= 1 << i
		tile = Vector2i(mask & 3, 3 + (mask >> 2))
	sprite.region_enabled = true
	sprite.region_rect = Rect2(tile * Vector2i(64, 80), Vector2i(64, 80))
	var foot := p * CELL + Vector2i(16, 16)
	sprite.position = foot - Vector2i(64, 144)
	sprite.z_index = foot.y >> 3

func _refresh() -> void:
	_scheduled = false
	if not is_inside_tree() or not has_node("Ground") or not has_node("Garden") or _tiles.is_empty():
		return
	var resized := _last_size != map_size
	if resized:
		for layer in _tiles:
			layer.clear()
		_last_size = map_size
	var dirty := {}
	var paving := {}
	var garden := {}
	var current := {}
	# Compare brush cells, then update only the affected intersections.
	for layer in [$Ground, $Garden]:
		var old: Dictionary = _previous.get(layer, {})
		var cells := {}
		for p in layer.get_used_cells():
			cells[p] = layer.get_cell_atlas_coords(p).x
		current[layer] = cells
		var changed := old.duplicate()
		changed.merge(cells)
		for p: Vector2i in changed:
			if not resized and old.get(p) == cells.get(p):
				continue
			if layer == $Garden:
				garden[p] = true
				for offset in FENCE_SIDES:
					garden[p + offset] = true
			elif not resized:
				for offset in CORNERS:
					dirty[p - offset] = true
				for delta in range(-2, 3):
					paving[p + Vector2i(delta, 0)] = true
					paving[p + Vector2i(0, delta)] = true
	_previous = current
	if resized:
		for y in map_size.y + 1:
			for x in map_size.x + 1:
				_transition(Vector2i(x, y))
				if x < map_size.x and y < map_size.y:
					_paving(Vector2i(x, y))
	else:
		for p in dirty:
			if Rect2i(Vector2i.ZERO, map_size + Vector2i.ONE).has_point(p):
				_transition(p)
		for p in paving:
			if Rect2i(Vector2i.ZERO, map_size).has_point(p):
				_paving(p)
	for p in garden:
		_garden(p)
	# Moving a cottage covers the garden underneath without deleting paint.
	for p in _plants:
		_plants[p].visible = not (Rect2i(blue_cottage, Vector2i(10, 8)).has_point(p)
			or Rect2i(red_cottage, Vector2i(10, 8)).has_point(p))
	if Engine.is_editor_hint():
		for i in 4:
			var cell: Vector2i = [blue_cottage, red_cottage, player_start, aki_shore][i]
			_preview[i].position = cell * CELL - Vector2i(16 if i < 2 else 0, 32 if i < 2 else 22)
			_preview[i].z_index = clampi((cell.y + (8 if i < 2 else 1)) * 4, 0, 4095)
		update_configuration_warnings()

func _get_configuration_warnings() -> PackedStringArray:
	return paint_warnings()

func paint_warnings() -> PackedStringArray:
	if not has_node("Ground") or not has_node("Garden"):
		return ["Keep both paint layers: Ground and Garden."]
	for layer in [$Ground, $Garden]:
		if layer.transform != Transform2D.IDENTITY or transform != Transform2D.IDENTITY:
			return ["Reset Town and its layers to their original transforms. Paint the tiles rather than moving the layer."]
		for p in layer.get_used_cells():
			if not Rect2i(Vector2i.ZERO, map_size).has_point(p):
				return ["%s has paint at %s outside Map Size. Erase it or expand the map." % [layer.name, p]]
	return []

func _point(p: Vector2i) -> Dictionary:
	return {"x": p.x, "y": p.y}

func snapshot() -> Dictionary:
	var ground := PackedStringArray()
	var props := PackedStringArray()
	for y in map_size.y:
		var line := ""
		var objects := ""
		for x in map_size.x:
			var p := Vector2i(x, y)
			line += GROUND[_ground(p)]
			var kind: int = $Garden.get_cell_atlas_coords(p).x
			objects += GARDEN[kind] if kind >= 0 else "."
		ground.append(line)
		props.append(objects)
	return {"ground": ground, "props": props, "spawn": _point(player_start), "beach": _point(aki_shore),
		"cottages": [{"roomId": "engawa_cottage_kitchen", "origin": _point(blue_cottage)},
			{"roomId": "next_door", "origin": _point(red_cottage)}]}
