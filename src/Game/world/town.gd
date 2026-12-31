@tool
extends Node2D
## Paint Ground and Garden with Godot's normal TileMap tools. The extra layers
## have no scene owner: only the brush strokes are saved or undoable.
## Paint outside Map Size and the canvas grows with it; see paint_warnings().

const CELL := 32
const MAX_SPAN := 512
const GROUND := "GPSWRD"
const GARDEN := "TFBL"
const INVALID_BOUNDS := Rect2i(0, -1, 0, -1)
const TERRAIN := preload("res://assets/original/seaside/terrain.png")
const WILDS := preload("res://assets/original/locales/wilds.png")
const GROVE := preload("res://assets/original/locales/grove.png")
const PLANTS := preload("res://assets/original/seaside/garden.png")
const HARBOUR_COTTAGE := preload("res://assets/original/locales/cottage_harbour.png")
const CEDAR_COTTAGE := preload("res://assets/original/locales/cottage_cedar.png")
const GARDEN_VARIANTS := {0: [0, 2, 4, 1], 2: [25, 26, 27, 14], 3: [10, 18, 28, 29]}
const FENCE_SIDES := [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]
const CORNERS := [Vector2i(-1, -1), Vector2i.UP, Vector2i.LEFT, Vector2i.ZERO]

## In tiles. Unpainted cells inside this rectangle are grass. Paint outside it
## is kept too: the map bounds grow to include every painted cell.
@export var map_size := Vector2i(44, 28):
	set(value):
		map_size = value.clampi(1, 512)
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
var _scheduled := false
var _brush_data: Array[PackedByteArray] = []
var _until_check := 0.0
var _bounds := Rect2i()
var _bounds_ok := false
var _last_bounds := INVALID_BOUNDS
var _last_map_size := Vector2i.ZERO
var _last_shift := Vector2i.ZERO
var _visual_shift := Vector2i.ZERO
var _runtime_valid := false

func _ready() -> void:
	if not has_node("Ground") or not has_node("Garden"):
		set_process(false)
		return
	var atlas := TileSetAtlasSource.new()
	atlas.texture = TERRAIN
	atlas.texture_region_size = Vector2i(16, 16)
	for row in 13:
		for column in (16 if row in [5, 6, 7] or row >= 9 else 6):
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
	_tiles.append(_sand_patch_layer(palette))
	if Engine.is_editor_hint():
		for art in ["traveller", "aki"]:
			var sprite := _sprite(load("res://assets/original/seaside/%s.png" % art))
			_preview.append(sprite)
	set_process(Engine.is_editor_hint())
	_refresh()

func cottages() -> Array[Node]:
	return get_children().filter(func(child: Node): return child.has_method("site") and child.has_method("room"))

func house_texture(room_id: String) -> Texture2D:
	for child in cottages():
		if child.has_method("facade_texture") and child.resolved_room_id() == room_id:
			return child.facade_texture()
	return CEDAR_COTTAGE if room_id == "next_door" else HARBOUR_COTTAGE

## Terrain has no sand overlay row. Derive masked sand patches from the base
## sand tiles so painted extensions can end cleanly against empty canvas.
func _sand_patch_layer(palette: TileSet) -> TileMapLayer:
	var source_image := TERRAIN.get_image()
	if source_image.is_compressed():
		source_image.decompress()
	source_image.convert(Image.FORMAT_RGBA8)
	var image := Image.create_empty(16 * 16, 5 * 16, false, Image.FORMAT_RGBA8)
	image.fill(Color(0, 0, 0, 0))
	for variant in 5:
		for mask in range(1, 15):
			for quadrant in 4:
				if not (mask & (1 << quadrant)):
					continue
				var qx := quadrant & 1
				var qy := quadrant >> 1
				var from := Vector2i(2 * 16 + qx * 8, variant * 16 + qy * 8)
				var to := Vector2i(mask * 16 + qx * 8, variant * 16 + qy * 8)
				image.blit_rect(source_image, Rect2i(from, Vector2i(8, 8)), to)
	var sand_atlas := TileSetAtlasSource.new()
	sand_atlas.texture = ImageTexture.create_from_image(image)
	sand_atlas.texture_region_size = Vector2i(16, 16)
	for variant in 5:
		for mask in range(1, 15):
			sand_atlas.create_tile(Vector2i(mask, variant))
	palette.add_source(sand_atlas, 1)
	var layer := TileMapLayer.new()
	layer.name = "SandPatch"
	layer.tile_set = palette
	layer.scale = Vector2(2, 2)
	layer.position = Vector2(-16, -16)
	layer.z_index = -12
	layer.collision_enabled = false
	layer.navigation_enabled = false
	add_child(layer)
	return layer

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

## Bounding rectangle of Map Size and every painted Ground or Garden cell.
## Coordinates stay plain integers until the span is known to fit, so far-away
## or negative paint cannot overflow a Rect2i or launch a huge render loop.
func _measure() -> Dictionary:
	var min_x := 0
	var min_y := 0
	var max_x := map_size.x - 1
	var max_y := map_size.y - 1
	for layer in [$Ground, $Garden]:
		for p: Vector2i in layer.get_used_cells():
			min_x = mini(min_x, p.x)
			min_y = mini(min_y, p.y)
			max_x = maxi(max_x, p.x)
			max_y = maxi(max_y, p.y)
	var width: int = max_x - min_x + 1
	var height: int = max_y - min_y + 1
	var measured := {"ok": width <= MAX_SPAN and height <= MAX_SPAN, "min_x": min_x, "min_y": min_y,
		"max_x": max_x, "max_y": max_y, "width": width, "height": height}
	if measured.ok:
		measured["origin"] = Vector2i(min_x, min_y)
		measured["size"] = Vector2i(width, height)
	return measured

## Ground material at an editor cell, or -1 where the canvas is void.
## Inside Map Size unpainted cells are grass. Beyond it only painted Ground
## and Garden cells have terrain. Neither people nor previews can cross voids.
func _ground(p: Vector2i) -> int:
	if not _bounds_ok or not _bounds.has_point(p):
		return -1
	var kind: int = $Ground.get_cell_atlas_coords(p).x
	if kind >= 0:
		return clampi(kind, 0, GROUND.length() - 1)
	if Rect2i(Vector2i.ZERO, map_size).has_point(p):
		return 0
	if $Garden.get_cell_atlas_coords(p).x >= 0:
		return 0
	return -1

func _variant(p: Vector2i, count: int) -> int:
	return posmod(hash(p), count)

func _transition(p: Vector2i) -> void:
	var grass := 0
	var path := 0
	var water := 0
	var sand := 0
	var solid := 0
	for i in 4:
		var kind := _ground(p + CORNERS[i])
		if kind < 0:
			continue
		solid += 1
		if kind != 2 and kind != 3:
			grass |= 1 << i
		if kind == 1:
			path |= 1 << i
		if kind == 3:
			water |= 1 << i
		if kind == 2:
			sand |= 1 << i
	_tiles[6].erase_cell(p)
	if solid == 0:
		_tiles[0].erase_cell(p)
		_tiles[1].erase_cell(p)
		_tiles[2].erase_cell(p)
		_tiles[3].erase_cell(p)
		return
	var variant := _variant(p, 5)
	# Continue a trail under an adjacent hard tile so it meets the kerb.
	if path in [1, 2, 4, 8]:
		var index := [1, 2, 4, 8].find(path)
		for axis in [1, 2]:
			var neighbour := _ground(p + CORNERS[index ^ axis])
			if neighbour in [4, 5]:
				path |= 1 << (index ^ axis)
	if solid == 4:
		_tiles[0].set_cell(p, 0, Vector2i(2, variant))
		var masks := [grass, path, water]
		for i in 3:
			var mask: int = masks[i]
			if mask == 0:
				_tiles[i + 1].erase_cell(p)
			else:
				var tile := Vector2i(mask, i + 5) if mask != 15 else Vector2i([0, 1, 3][i], variant)
				if i == 0 and mask == 15:
					var index := posmod(p.y, 8) * 8 + posmod(p.x, 8)
					tile = Vector2i(index % 16, 9 + (index >> 4))
				_tiles[i + 1].set_cell(p, 0, tile)
		return
	# A corner of this dual-grid cell is void. Leave the base clear and draw
	# only overlays for painted corners, so nothing spills into empty canvas.
	_tiles[0].erase_cell(p)
	var masks := [grass, path, water]
	for i in 3:
		var mask: int = masks[i]
		if mask == 0:
			_tiles[i + 1].erase_cell(p)
		else:
			_tiles[i + 1].set_cell(p, 0, Vector2i(mask, i + 5))
	if sand != 0:
		_tiles[6].set_cell(p, 1, Vector2i(sand, variant))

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
	var kind: int = clampi($Garden.get_cell_atlas_coords(p).x, -1, GARDEN.length() - 1)
	if kind < 0 or not _bounds_ok or not _bounds.has_point(p):
		if _plants.has(p):
			_plants[p].queue_free()
			_plants.erase(p)
		return
	if not _plants.has(p):
		_plants[p] = _sprite(PLANTS)
	var sprite: Sprite2D = _plants[p]
	sprite.region_enabled = true
	if kind == 1:
		# Fence atlas: left/right select the column, up/down select the row.
		var mask := 0
		for i in 4:
			var next: Vector2i = p + FENCE_SIDES[i]
			if $Garden.get_cell_atlas_coords(next).x == 1:
				mask |= 1 << i
		var tile := Vector2i(mask & 3, 3 + (mask >> 2))
		sprite.texture = PLANTS
		sprite.region_rect = Rect2(tile * Vector2i(64, 80), Vector2i(64, 80))
		sprite.offset = Vector2.ZERO
	else:
		var choices: Array = GARDEN_VARIANTS[kind]
		var index: int = choices[_variant(p, choices.size())]
		sprite.texture = WILDS if kind == 0 else GROVE
		sprite.region_rect = Rect2(Vector2i(index % 5, index / 5) * Vector2i(192, 176), Vector2i(192, 176))
		# Keep the old garden origin for depth sorting and editor rebasing.
		sprite.offset = Vector2(-64, -88)
	var foot := p * CELL + Vector2i(16, 16)
	sprite.position = Vector2(foot - Vector2i(64, 144)) + Vector2(_visual_shift * CELL)
	# Depth follows the normalized map, so negative editor rows stay above ground.
	sprite.z_index = clampi((foot.y - _bounds.position.y * CELL) >> 3, 0, 4095)

func _clear_plants() -> void:
	for p: Vector2i in _plants:
		_plants[p].queue_free()
	_plants.clear()

func _place_layers() -> void:
	var offset := Vector2(_visual_shift * CELL)
	if has_node("Ornaments"):
		$Ornaments.position = offset
		$Ornaments.set_depth_offset(-_bounds.position.y * CELL)
	for i in _tiles.size():
		# SandPatch (6) shares the half-cell grid of the four transition layers.
		_tiles[i].position = (Vector2(-16, -16) if i < 4 or i == 6 else Vector2.ZERO) + offset
	var art := get_node_or_null("LocaleArt") as Node2D
	if art != null:
		art.position = offset
		for layer in art.get_children():
			if layer.has_method("set_depth_offset"):
				layer.set_depth_offset(-_bounds.position.y * CELL)

func _mark_ground_change(p: Vector2i, dirty: Dictionary, paving: Dictionary) -> void:
	for offset in CORNERS:
		dirty[p - offset] = true
	for delta in range(-2, 3):
		paving[p + Vector2i(delta, 0)] = true
		paving[p + Vector2i(0, delta)] = true

func _update_previews() -> void:
	if not Engine.is_editor_hint():
		return
	for house in cottages():
		house.queue_redraw()
	var top: int = _bounds.position.y if _bounds_ok else 0
	for i in 2:
		var cell: Vector2i = [player_start, aki_shore][i]
		_preview[i].position = cell * CELL - Vector2i(0, 22)
		_preview[i].z_index = clampi((cell.y - top + 1) * 4, 0, 4095)
	update_configuration_warnings()

func _refresh() -> void:
	_scheduled = false
	if not is_inside_tree() or not has_node("Ground") or not has_node("Garden") or _tiles.is_empty():
		return
	var measured := _measure()
	var current := {}
	for layer in [$Ground, $Garden]:
		var cells := {}
		for p: Vector2i in layer.get_used_cells():
			cells[p] = layer.get_cell_atlas_coords(p).x
		current[layer] = cells
	if not measured.ok:
		# Too far apart to draw: stay safe and let paint_warnings explain.
		_previous = current
		_bounds_ok = false
		_last_bounds = INVALID_BOUNDS
		_last_map_size = Vector2i.ZERO
		for layer in _tiles:
			layer.clear()
		_clear_plants()
		_update_previews()
		return
	var rect := Rect2i(measured.origin, measured.size)
	_bounds = rect
	_bounds_ok = true
	var shift := -rect.position if _runtime_valid else Vector2i.ZERO
	# Editor paint can grow or shrink the bounds with local updates only. Redraw
	# everything when the origin shifts, Map Size changes, the last pass was
	# invalid, or the running game's filled rectangle changes.
	var rebuilt := (_last_shift != shift or _last_bounds == INVALID_BOUNDS
		or _last_map_size != map_size or (_runtime_valid and _last_bounds != rect))
	if rebuilt:
		for layer in _tiles:
			layer.clear()
		_clear_plants()
		_last_map_size = map_size
		_last_shift = shift
		_visual_shift = shift
	var dirty := {}
	var paving := {}
	var garden := {}
	# Compare brush cells, then update only the affected intersections.
	for layer in [$Ground, $Garden]:
		var old: Dictionary = _previous.get(layer, {})
		var cells: Dictionary = current[layer]
		var changed := old.duplicate()
		changed.merge(cells)
		for p: Vector2i in changed:
			if not rebuilt and old.get(p) == cells.get(p):
				continue
			if layer == $Garden:
				garden[p] = true
				if not rebuilt:
					for offset in FENCE_SIDES:
						garden[p + offset] = true
					# Outside Map Size a Garden square also brings its own grass.
					if not Rect2i(Vector2i.ZERO, map_size).has_point(p):
						_mark_ground_change(p, dirty, paving)
			elif not rebuilt:
				_mark_ground_change(p, dirty, paving)
	_previous = current
	_last_bounds = rect
	# Keeps generated layers and locale art aligned, including their depth offset
	# when negative paint moves the top of the canvas.
	_place_layers()
	if rebuilt:
		for y in range(rect.position.y, rect.end.y + 1):
			for x in range(rect.position.x, rect.end.x + 1):
				_transition(Vector2i(x, y))
		for y in range(rect.position.y, rect.end.y):
			for x in range(rect.position.x, rect.end.x):
				_paving(Vector2i(x, y))
		for p: Vector2i in current[$Garden]:
			_garden(p)
	else:
		# Cells just outside the new bounds simply erase themselves.
		for p: Vector2i in dirty:
			_transition(p)
		for p: Vector2i in paving:
			_paving(p)
		for p: Vector2i in garden:
			_garden(p)
	# Moving a cottage covers the garden underneath without deleting paint.
	var lots := cottages().map(func(h): return Rect2i(h.origin_cell(), Vector2i(10,8)))
	for p: Vector2i in _plants:
		var sprite: Sprite2D = _plants[p]
		sprite.position = Vector2(p * CELL + Vector2i(16, 16) - Vector2i(64, 144)) + Vector2(_visual_shift * CELL)
		sprite.z_index = clampi(((p.y - rect.position.y) * CELL + 16) >> 3, 0, 4095)
		sprite.visible = not lots.any(func(lot): return lot.has_point(p))
	_update_previews()

func _get_configuration_warnings() -> PackedStringArray:
	return paint_warnings()

func paint_warnings() -> PackedStringArray:
	if not has_node("Ground") or not has_node("Garden"):
		return ["Keep both paint layers: Ground and Garden."]
	for layer in [$Ground, $Garden]:
		if layer.transform != Transform2D.IDENTITY or transform != Transform2D.IDENTITY:
			return ["Reset Town and its layers to their original transforms. Paint the tiles rather than moving the layer."]
	var measured := _measure()
	if not measured.ok:
		return ["Paint spans %d × %d tiles, from (%d, %d) to (%d, %d). The largest map is %d × %d tiles; erase or move the farthest paint." % [
			measured.width, measured.height, measured.min_x, measured.min_y, measured.max_x, measured.max_y, MAX_SPAN, MAX_SPAN]]
	for house in cottages():
		for warning in house.room_warnings():
			if warning.contains("left out"):
				return ["%s: %s" % [house.name,warning]]
	_activate_runtime()
	return []

## Called once the running game accepts the canvas. Generated artwork follows
## the exported, normalized coordinates; editor coordinates stay unshifted.
func _activate_runtime() -> void:
	if Engine.is_editor_hint() or _runtime_valid or not is_inside_tree():
		return
	if not has_node("Ground") or not has_node("Garden"):
		return
	_runtime_valid = true
	for layer in [$Ground, $Garden]:
		layer.visible = false
	if _tiles.is_empty():
		return
	var measured := _measure()
	if not measured.ok:
		return
	var rect := Rect2i(measured.origin, measured.size)
	# Without paint outside Map Size the editor picture already matches the export.
	if rect != Rect2i(Vector2i.ZERO, map_size) or _last_bounds != rect:
		_last_bounds = INVALID_BOUNDS
		_refresh()

func _point(p: Vector2i) -> Dictionary:
	return {"x": p.x, "y": p.y}

## Exported grid in normalized local coordinates: the upper-left of the painted
## bounds becomes (0, 0), and markers move with it. A dot denotes void.
func snapshot() -> Dictionary:
	var ground := PackedStringArray()
	var props := PackedStringArray()
	var measured := _measure()
	var origin: Vector2i = measured.origin if measured.ok else Vector2i.ZERO
	if measured.ok:
		var size: Vector2i = measured.size
		for y in size.y:
			var line := ""
			var objects := ""
			for x in size.x:
				var p := origin + Vector2i(x, y)
				var kind: int = $Ground.get_cell_atlas_coords(p).x
				var plant: int = $Garden.get_cell_atlas_coords(p).x
				var empty := "G" if plant >= 0 or Rect2i(Vector2i.ZERO, map_size).has_point(p) else "."
				line += GROUND[clampi(kind, 0, GROUND.length() - 1)] if kind >= 0 else empty
				objects += GARDEN[clampi(plant, 0, GARDEN.length() - 1)] if plant >= 0 else "."
			ground.append(line)
			props.append(objects)
	var sites := []
	var interiors := []
	for house in cottages():
		var site: Dictionary = house.site()
		site.origin = _point(house.origin_cell() - origin)
		sites.append(site)
		interiors.append(house.room())
	return {"ground": ground, "props": props, "spawn": _point(player_start - origin), "beach": _point(aki_shore - origin),
		"cottages": sites, "interiors": interiors}
