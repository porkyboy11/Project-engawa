@tool
extends Node2D
## Paint Ground and Garden with Godot's normal TileMap tools. The extra layers
## have no scene owner: only the brush strokes are saved or undoable.
## Paint outside Map Size and the canvas grows with it; see paint_warnings().

const CELL := 32
const MAX_SPAN := 512
const GROUND := "GPSWRD"
const BOARDWALK := preload("res://world/boardwalk.gd")
const GARDEN := "TFBL"
const INVALID_BOUNDS := Rect2i(0, -1, 0, -1)
const TERRAIN := preload("res://assets/original/seaside/terrain.png")
const ROAD_TURNS := preload("res://assets/original/seaside/road_turns.png")
const ROAD_TURN_SOURCE := 2
const ROAD_TURN_SPAN := 4
const ROAD_TURN_AXES := [Vector2i.RIGHT, Vector2i.DOWN, Vector2i.LEFT, Vector2i.UP]
const WILDS := preload("res://assets/original/locales/wilds.png")
const GROVE := preload("res://assets/original/locales/grove.png")
const PLANTS := preload("res://assets/original/seaside/garden.png")
const HARBOUR_COTTAGE := preload("res://assets/original/locales/cottage_harbour.png")
const CEDAR_COTTAGE := preload("res://assets/original/locales/cottage_cedar.png")
const INSIDE_TEXTURE := preload("res://assets/original/seaside/inside.png")
const GARDEN_VARIANTS := {0: [0, 2, 4, 1], 2: [25, 26, 27, 14], 3: [10, 18, 28, 29]}
const FENCE_SIDES := [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]
const CORNERS := [Vector2i(-1, -1), Vector2i.UP, Vector2i.LEFT, Vector2i.ZERO]
const CELL_PX := 32
const OUTDOOR_OBJECT := preload("res://world/outdoor_object.gd")
const OUTDOOR_SCRIPT_PATH := "res://world/outdoor_object.gd"
const DESTINATION_SCRIPT_PATH := "res://world/destination.gd"
const OUTDOOR_AUTO_OFFSET := Vector2i(-1, -1)
const OUTDOOR_NO_PORT := Vector2i(2147483647, 2147483647)
const MIN_POPULATION_SEED := -2147483648
const MAX_POPULATION_SEED := 2147483647
const MIN_PARENT_AGE_GAP := 12
const MIN_GRANDPARENT_AGE_GAP := 24
## Built-in residents that authored ties may reference. Hana and Sachi only
## exist while the third_cottage does; Aki and Mio are always present.
const BUILT_IN_FAMILY := {
	"neighbour": {"name": "Aki", "roomId": "next_door", "lifeStage": "adult"},
	"mio": {"name": "Mio", "roomId": "next_door", "lifeStage": "child"},
	"hana": {"name": "Hana", "roomId": "third_cottage", "lifeStage": "adult"},
	"sachi": {"name": "Sachi", "roomId": "third_cottage", "lifeStage": "elder"},
}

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

@export_group("Population")
## Optional town-wide seed for opted-in variation. Only residents with Vary
## Leisure or Vary Needs are affected. 0 leaves names, homes, ties and
## appearance fixed.
@export var population_seed := 0
## Direct authored family and caregiver facts between residents, including
## links across cottages and to the built-in residents. Each link stores one
## fact; sibling and partner are symmetric. Built-in ties for Aki, Mio, Hana
## and Sachi stay in the simulation and are not listed here.
@export var family_ties: Array[FamilyTie] = []

var _tiles: Array[TileMapLayer] = []
var _previous: Dictionary = {}
var _road_turn_cells: Dictionary = {}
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
	BOARDWALK.install(palette)
	var turns := TileSetAtlasSource.new()
	turns.texture = ROAD_TURNS
	turns.texture_region_size = Vector2i(16, 16)
	for row in 6:
		for column in 4 * ROAD_TURN_SPAN * ROAD_TURN_SPAN:
			turns.create_tile(Vector2i(column, row))
	palette.add_source(turns, ROAD_TURN_SOURCE)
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
	if Engine.is_editor_hint():
		_brush_data = [$Ground.tile_map_data, $Garden.tile_map_data]
	_refresh()

func cottages() -> Array[Node]:
	return get_children().filter(func(child: Node): return child.has_method("site") and child.has_method("room"))

## Direct Town children using outdoor_object.gd (or declaring the same
## marker). Cottages are never treated as outdoor objects.
func outdoor_objects() -> Array[Node]:
	var result: Array[Node] = []
	for child in get_children():
		if not (child is Node2D):
			continue
		if child.has_method("site") and child.has_method("room"):
			continue
		var script: Script = child.get_script() as Script
		var outdoor_path := script != null and script.resource_path == OUTDOOR_SCRIPT_PATH
		if outdoor_path or child.has_method("_is_outdoor_object"):
			result.append(child)
	return result

func house_texture(room_id: String) -> Texture2D:
	for child in cottages():
		if child.has_method("facade_texture") and child.resolved_room_id() == room_id:
			return child.facade_texture()
	return CEDAR_COTTAGE if room_id == "next_door" else HARBOUR_COTTAGE

func interior_texture(room_id: String) -> Texture2D:
	for child in cottages():
		if child.has_method("interior_texture") and child.resolved_room_id() == room_id:
			return child.interior_texture()
	return INSIDE_TEXTURE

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
	# Compare packed strokes only in the editor. F5 uses the saved layout.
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
		# Draw sea beneath a jetty instead of wrapping each plank in surf.
		# The exported ground and collision stay walkable decking.
		if kind == 5 and BOARDWALK.is_waterfront(p + CORNERS[i], _ground):
			kind = 3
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

## A three-wide elbow has a 3×3 core and a full strip at each mouth.
## Find that footprint starting at the outside corner in each orientation.
func _road_turn_fits(corner: Vector2i, across: Vector2i, down: Vector2i, ground: Dictionary) -> bool:
	if _ground(corner + (across + down) * 3) not in [0, 1, 2, 3]:
		return false
	# Open shoulders distinguish an elbow from a plaza or an intersection.
	for i in range(-1, 5):
		if ground.get(corner + across * i - down) == 4 or ground.get(corner + down * i - across) == 4:
			return false
	if ground.get(corner + across * 4 + down * 3) == 4 or ground.get(corner + across * 3 + down * 4) == 4:
		return false
	for y in ROAD_TURN_SPAN:
		for x in ROAD_TURN_SPAN:
			if x == 3 and y == 3:
				continue
			if ground.get(corner + across * x + down * y) != 4:
				return false
	return true

func _find_road_turns(ground: Dictionary) -> Dictionary:
	var footprints := {}
	var claimed := {}
	var overlapping := {}
	for corner: Vector2i in ground:
		if ground[corner] != 4:
			continue
		for facing in ROAD_TURN_AXES.size():
			var across: Vector2i = ROAD_TURN_AXES[facing]
			var down: Vector2i = ROAD_TURN_AXES[(facing + 1) % 4]
			if ground.get(corner - across) == 4 or ground.get(corner - down) == 4:
				continue
			if not _road_turn_fits(corner, across, down, ground):
				continue
			var footprint := {}
			for y in ROAD_TURN_SPAN:
				for x in ROAD_TURN_SPAN:
					var p := corner + across * x + down * y
					footprint[p] = facing * ROAD_TURN_SPAN * ROAD_TURN_SPAN + y * ROAD_TURN_SPAN + x
					if claimed.has(p):
						overlapping[claimed[p]] = true
						overlapping[corner] = true
					else:
						claimed[p] = corner
			footprints[corner] = footprint
			break
	var cells := {}
	for corner: Vector2i in footprints:
		# Two tight turns can claim the same approach strip. Keep the existing
		# paint in that case rather than allowing one patch to truncate another.
		if not overlapping.has(corner):
			cells.merge(footprints[corner])
	return cells

func _paving(p: Vector2i) -> void:
	_tiles[5].erase_cell(p)
	if _road_turn_cells.has(p):
		var column: int = _road_turn_cells[p]
		_tiles[4].set_cell(p, ROAD_TURN_SOURCE, Vector2i(column, _variant(p, 5)))
		_tiles[5].set_cell(p, ROAD_TURN_SOURCE, Vector2i(column, 5))
		return
	var kind := _ground(p)
	if kind < 4:
		_tiles[4].erase_cell(p)
		return
	_tiles[4].set_cell(p, 0, Vector2i(kind, _variant(p, 5)))
	if kind == 5:
		BOARDWALK.paint(_tiles[4], p, _ground)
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
		for side in FENCE_SIDES:
			if _ground(p + side) == 5:
				dirty[p + side - offset] = true
	for delta in range(-2, 3):
		paving[p + Vector2i(delta, 0)] = true
		paving[p + Vector2i(0, delta)] = true

func _update_previews() -> void:
	if not Engine.is_editor_hint():
		return
	for house in cottages():
		house.queue_redraw()
	for outdoor in outdoor_objects():
		if outdoor is Node2D:
			(outdoor as Node2D).queue_redraw()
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
		_road_turn_cells.clear()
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
	var road_turn_cells := _find_road_turns(current[$Ground])
	if not rebuilt:
		var turn_cells := _road_turn_cells.duplicate()
		turn_cells.merge(road_turn_cells)
		for p: Vector2i in turn_cells:
			if _road_turn_cells.get(p) != road_turn_cells.get(p):
				paving[p] = true
	_road_turn_cells = road_turn_cells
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
	# Moving or resizing a cottage covers the garden underneath without
	# deleting paint. Use each house's actual outer footprint.
	var lots := cottages().map(func(h): return Rect2i(h.origin_cell(), _house_footprint(h)))
	for p: Vector2i in _plants:
		var sprite: Sprite2D = _plants[p]
		sprite.position = Vector2(p * CELL + Vector2i(16, 16) - Vector2i(64, 144)) + Vector2(_visual_shift * CELL)
		sprite.z_index = clampi(((p.y - rect.position.y) * CELL + 16) >> 3, 0, 4095)
		sprite.visible = not lots.any(func(lot): return lot.has_point(p))
	_update_previews()

func _house_footprint(house: Node) -> Vector2i:
	if house.has_method("footprint_size"):
		var measured: Variant = house.call("footprint_size")
		if measured is Vector2i:
			return measured as Vector2i
	return Vector2i(10, 8)

func _get_configuration_warnings() -> PackedStringArray:
	# The Inspector shows every household warning, including advisory ones that
	# do not stop play or export (for example a suffixed duplicate resident ID).
	var warnings := paint_warnings()
	for warning in household_warnings():
		if not warnings.has(warning):
			warnings.append(warning)
	for warning in outdoor_warnings():
		if not warnings.has(warning):
			warnings.append(warning)
	return warnings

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
	# Overlapping outdoor solid objects or footprints over a cottage are
	# invalid; blocked interaction cells and unreachable areas stay advisory.
	for warning in _build_outdoor_layout()["warnings"]:
		if String(warning).contains("left out"):
			return [String(warning)]
	# Households whose authored residents or room are left out of the export
	# block play/export just like left-out furniture. Clamped or suffixed values
	# stay advisory and only appear in the Inspector.
	var household := _household_report()
	var blockers: PackedStringArray = household["blockers"]
	for blocker in _family_report(household["entries"])["blockers"]:
		if not blockers.has(blocker):
			blockers.append(blocker)
	if not blockers.is_empty():
		return blockers
	_activate_runtime()
	return []

# --- Authored households (extra cottages) -----------------------------------

## Validates extra cottages as households in tree order. Resident IDs share one
## town-wide pool with the built-in identities reserved first, so duplicate
## authored IDs are suffixed the same way wherever they appear.
## Returns { entries, warnings, blockers }.
func _household_report() -> Dictionary:
	var entries := []
	var warnings := PackedStringArray()
	var blockers := PackedStringArray()
	var used_ids := {}
	for reserved in ResidentSpec.CORE_RESIDENT_IDS:
		used_ids[reserved] = true
	var explicit_ids := {}
	for house in cottages():
		if not ("residents" in house): continue
		for spec in house.residents:
			if spec != null: explicit_ids[spec.resident_id.strip_edges()] = true
	var owners := {}
	for house in cottages():
		if not house.has_method("household_report"):
			continue
		# A rejected duplicate room must not consume resident IDs.
		var pool: Dictionary = used_ids.duplicate()
		var report: Dictionary = house.call("household_report", pool, explicit_ids)
		for warning in report.get("warnings", PackedStringArray()):
			warnings.append("%s: %s" % [house.name, warning])
		for blocker in report.get("blockers", PackedStringArray()):
			blockers.append("%s: %s" % [house.name, blocker])
		if not bool(report.get("present", false)):
			continue
		var entry: Dictionary = report["entry"]
		var entry_room := String(entry["roomId"])
		if owners.has(entry_room):
			var message := "Household for room '%s' is left out because cottage '%s' already owns that room ID." % [entry_room, owners[entry_room]]
			warnings.append("%s: %s" % [house.name, message])
			blockers.append("%s: %s" % [house.name, message])
			continue
		owners[entry_room] = house.name
		used_ids = pool
		entries.append(entry)
	return {"entries": entries, "warnings": warnings, "blockers": blockers}

## Household entries exactly as they appear in snapshot()["households"].
## Empty for the stock town, which has only the three built-in homes.
func households() -> Array:
	return _household_report()["entries"]

## Every household authoring warning for the town, prefixed with the cottage name.
## Includes advisory items (suffixed IDs, clamped ranges) and left-out blockers.
## Town-level family tie and population seed warnings are included too.
func household_warnings() -> PackedStringArray:
	var report := _household_report()
	var warnings: PackedStringArray = report["warnings"]
	for warning in _family_report(report["entries"])["warnings"]:
		if not warnings.has(warning):
			warnings.append(warning)
	return warnings

## Town-level family tie and population seed warnings, including blockers and
## the advisory age and missing-caregiver notes.
func family_warnings() -> PackedStringArray:
	return _family_report(_household_report()["entries"])["warnings"]

func _population_seed_value() -> int:
	return clampi(int(population_seed), MIN_POPULATION_SEED, MAX_POPULATION_SEED)

func _family_pair_key(first: String, second: String) -> String:
	var pair: Array = [first, second]
	pair.sort()
	return "%s|%s" % [pair[0], pair[1]]

func _family_fact_key(from_id: String, kind: String, to_id: String) -> String:
	if FamilyTie.is_symmetric(kind):
		return "%s|%s" % [_family_pair_key(from_id, to_id), kind]
	return "%s|%s|%s" % [from_id, kind, to_id]

func _family_fact_text(fact: Dictionary) -> String:
	var from_id := String(fact["from"])
	var kind := String(fact["kind"])
	var to_id := String(fact["to"])
	if kind == "sibling":
		return "'%s' and '%s' are siblings" % [from_id, to_id]
	if kind == "partner":
		return "'%s' and '%s' are partners" % [from_id, to_id]
	if kind == "caregiver":
		return "'%s' is a caregiver for '%s'" % [from_id, to_id]
	return "'%s' is the %s of '%s'" % [from_id, kind, to_id]

func _family_resident_label(info: Dictionary) -> String:
	return "'%s' (%s)" % [String(info["name"]), String(info["id"])]

func _family_record_fact(fact: Dictionary, graph: Dictionary, pair_facts: Dictionary, fact_index: Dictionary) -> void:
	var from_id := String(fact["from"])
	var kind := String(fact["kind"])
	var to_id := String(fact["to"])
	fact_index[_family_fact_key(from_id, kind, to_id)] = fact
	var pair_key := _family_pair_key(from_id, to_id)
	var facts: Array = pair_facts.get(pair_key, [])
	facts.append(fact)
	pair_facts[pair_key] = facts
	if kind in ["parent", "grandparent"]:
		var edges: Dictionary = graph.get(from_id, {})
		edges[to_id] = true
		graph[from_id] = edges

func _family_reachable(graph: Dictionary, start_id: String, target_id: String) -> bool:
	if start_id == target_id:
		return true
	var pending: Array[String] = [start_id]
	var seen := {start_id: true}
	while not pending.is_empty():
		var current: String = pending.pop_back()
		var neighbours: Dictionary = graph.get(current, {})
		for next_key in neighbours.keys():
			var next_id := String(next_key)
			if next_id == target_id:
				return true
			if not seen.has(next_id):
				seen[next_id] = true
				pending.append(next_id)
	return false

func _family_exported_hint(raw_id: String, compiled_ids: Dictionary) -> String:
	var exported := PackedStringArray()
	for key in compiled_ids.keys():
		var text := String(key)
		if text == raw_id:
			exported.append(text)
		elif text.begins_with(raw_id + "_"):
			var tail := text.substr(raw_id.length() + 1)
			if tail.is_valid_int():
				exported.append(text)
	if exported.is_empty():
		return ""
	exported.sort()
	return " (exported as %s)" % ", ".join(exported)

func _resolve_family_endpoint(raw_text: String, role: String, raw_authored: Dictionary, compiled_ids: Dictionary, compiled_authored: Dictionary, third_present: bool) -> Dictionary:
	var result := {"ok": false, "id": "", "message": ""}
	var id := raw_text.strip_edges()
	if id.is_empty():
		result["message"] = "%s ID is empty" % role
		return result
	if not ResidentSpec.is_valid_id(id):
		result["message"] = "%s ID '%s' is not a stable Resident ID: use lowercase letters, digits and underscores, starting with a letter" % [role, id]
		return result
	if id == "traveller":
		result["message"] = "%s ID 'traveller' is the player, not a resident; family ties only link the town's residents" % role
		return result
	var authored_count := int(raw_authored.get(id, 0))
	if BUILT_IN_FAMILY.has(id):
		var built_in: Dictionary = BUILT_IN_FAMILY[id]
		if authored_count > 0:
			result["message"] = "%s ID '%s' is ambiguous: it names built-in resident %s and also %d authored resident slot%s. Give the authored resident a unique explicit Resident ID instead of relying on an automatic suffix" % [
				role, id, String(built_in["name"]), authored_count, "" if authored_count == 1 else "s"]
			return result
		if id in ["hana", "sachi"] and not third_present:
			result["message"] = "%s ID '%s' names built-in resident %s, who is only present when the third_cottage exists" % [role, id, String(built_in["name"])]
			return result
		result["ok"] = true
		result["id"] = id
		return result
	if authored_count > 1:
		result["message"] = "%s ID '%s' is ambiguous: %d residents use that Resident ID%s. Give each linked person a unique explicit Resident ID; ties never use automatic export suffixes" % [
			role, id, authored_count, _family_exported_hint(id, compiled_ids)]
		return result
	if authored_count == 1:
		if compiled_authored.has(id):
			result["ok"] = true
			result["id"] = id
			return result
		var suffix_hint := _family_exported_hint(id, compiled_ids)
		if compiled_ids.has(id) or not suffix_hint.is_empty():
			result["message"] = "%s ID '%s' is ambiguous because its exported ID collides with another resident%s. Ties never use automatic export suffixes; give each linked person a unique explicit Resident ID" % [role, id, suffix_hint]
			return result
		result["message"] = "%s ID '%s' names an authored resident who is left out of the exported households. Fix that household's warnings or remove the link" % [role, id]
		return result
	if compiled_ids.has(id):
		result["message"] = "%s ID '%s' is an automatic export ID, not an authored Resident ID. Do not link to export suffixes; rename the linked resident to a unique explicit ID and update the tie" % [role, id]
		return result
	result["message"] = "%s ID '%s' does not match any resident in the town" % [role, id]
	return result

func _family_role_conflict(from_id: String, kind: String, to_id: String, graph: Dictionary, pair_facts: Dictionary) -> String:
	var existing: Array = pair_facts.get(_family_pair_key(from_id, to_id), [])
	var from_ancestor := _family_reachable(graph, from_id, to_id)
	var to_ancestor := _family_reachable(graph, to_id, from_id)
	for fact in existing:
		if (kind == "partner" and fact.kind == "caregiver") or (kind == "caregiver" and fact.kind == "partner"):
			return "a caregiver and their dependant cannot also be partners"
	if kind == "partner":
		for raw_fact in existing:
			var fact: Dictionary = raw_fact
			var other := String(fact["kind"])
			if other in ["parent", "grandparent", "sibling"]:
				return "%s, so they cannot also be partners" % _family_fact_text(fact)
		if from_ancestor or to_ancestor:
			return "one is already an ancestor of the other, so they cannot also be partners"
		return ""
	if kind == "sibling":
		for raw_fact in existing:
			var fact: Dictionary = raw_fact
			var other := String(fact["kind"])
			if other in ["parent", "grandparent", "partner"]:
				return "%s, so they cannot also be siblings" % _family_fact_text(fact)
		if from_ancestor or to_ancestor:
			return "one is already an ancestor of the other, so they cannot also be siblings"
		return ""
	if kind in ["parent", "grandparent"]:
		for raw_fact in existing:
			var fact: Dictionary = raw_fact
			var other := String(fact["kind"])
			if other in ["partner", "sibling"]:
				return "%s, so they cannot also be %s and child" % [_family_fact_text(fact), "parent" if kind == "parent" else "grandparent"]
			if other in ["parent", "grandparent"]:
				return "%s, so the same pair cannot have two ancestry roles" % _family_fact_text(fact)
		# Adding a parent can connect two previously separate branches. Check
		# existing links as well, so entry order doesn't change the verdict.
		for facts in pair_facts.values():
			for prior in facts:
				if prior.kind not in ["partner", "sibling"]: continue
				for ends in [[prior.from, prior.to], [prior.to, prior.from]]:
					if _family_reachable(graph, ends[0], from_id) and _family_reachable(graph, to_id, ends[1]):
						return "%s, so one cannot be an ancestor of the other" % _family_fact_text(prior)
		return ""
	return ""

## Validates Town.family_ties against the compiled roster, built-in residents
## and built-in ties. Returns { ties, warnings, blockers }. Only valid authored
## ties are emitted; built-in ties are used for validation and never exported.
func _family_report(entries: Array, links: Array = family_ties) -> Dictionary:
	var warnings := PackedStringArray()
	var blockers := PackedStringArray()
	var ties: Array = []
	var seed_value := int(population_seed)
	var normalized_seed := _population_seed_value()
	if seed_value != normalized_seed:
		warnings.append("Population Seed %d is outside %d..%d; town uses %d instead." % [
			seed_value, MIN_POPULATION_SEED, MAX_POPULATION_SEED, normalized_seed])

	var third_present := false
	for house in cottages():
		if house.has_method("resolved_room_id") and String(house.call("resolved_room_id")) == "third_cottage":
			third_present = true
			break

	var residents := {}
	for built_in_id in BUILT_IN_FAMILY.keys():
		var built_in_key := String(built_in_id)
		if built_in_key in ["hana", "sachi"] and not third_present:
			continue
		var info: Dictionary = BUILT_IN_FAMILY[built_in_key]
		residents[built_in_key] = {
			"id": built_in_key,
			"name": String(info["name"]),
			"roomId": String(info["roomId"]),
			"lifeStage": String(info["lifeStage"]),
			"age": 0,
			"builtin": true,
		}
	var compiled_authored := {}
	for raw_entry in entries:
		var entry: Dictionary = raw_entry
		var room_id := String(entry["roomId"])
		for raw_resident in entry["residents"]:
			var resident: Dictionary = raw_resident
			var resident_id := String(resident["id"])
			var resident_info := {
				"id": resident_id,
				"name": String(resident.get("name", "")),
				"roomId": room_id,
				"lifeStage": String(resident.get("lifeStage", ResidentSpec.DEFAULT_LIFE_STAGE)),
				"age": int(resident.get("age", 0)),
				"builtin": false,
			}
			residents[resident_id] = resident_info
			compiled_authored[resident_id] = resident_info
	var compiled_ids := {}
	for resident_key in residents.keys():
		compiled_ids[String(resident_key)] = true

	# Raw Resident IDs come from the scene, never from compiled export suffixes.
	var raw_authored := {}
	for house in cottages():
		var specs: Variant = house.get("residents")
		if not (specs is Array):
			continue
		for raw_spec in specs:
			if raw_spec == null or not (raw_spec is Object):
				continue
			var raw_id := String((raw_spec as Object).get("resident_id")).strip_edges()
			if ResidentSpec.is_valid_id(raw_id):
				raw_authored[raw_id] = int(raw_authored.get(raw_id, 0)) + 1

	var graph := {}
	var pair_facts := {}
	var fact_index := {}
	var accepted_facts: Array = []
	var built_in_facts := [
		{"from": "neighbour", "kind": "parent", "to": "mio"},
		{"from": "neighbour", "kind": "caregiver", "to": "mio"},
	]
	if third_present:
		built_in_facts.append({"from": "sachi", "kind": "grandparent", "to": "hana"})
	for raw_fact in built_in_facts:
		var built_in_fact: Dictionary = raw_fact
		built_in_fact["builtin"] = true
		built_in_fact["slot"] = -1
		_family_record_fact(built_in_fact, graph, pair_facts, fact_index)
		accepted_facts.append(built_in_fact)

	for index in links.size():
		var tie: FamilyTie = links[index]
		var slot := index + 1
		if tie == null:
			var empty_message := "Family tie slot %d is empty; create a Family Tie or remove the slot." % slot
			warnings.append(empty_message)
			blockers.append(empty_message)
			continue
		var prefix := "Family tie %d: " % slot
		var kind := String(tie.kind).strip_edges()
		if not FamilyTie.is_valid_kind(kind):
			var kind_message := "%sunknown kind '%s'. Use parent, grandparent, sibling, partner or caregiver." % [prefix, String(tie.kind)]
			warnings.append(kind_message)
			blockers.append(kind_message)
			continue
		var from_result := _resolve_family_endpoint(String(tie.from_id), "From", raw_authored, compiled_ids, compiled_authored, third_present)
		if not bool(from_result["ok"]):
			var from_message := "%s%s." % [prefix, String(from_result["message"])]
			warnings.append(from_message)
			blockers.append(from_message)
			continue
		var to_result := _resolve_family_endpoint(String(tie.to_id), "To", raw_authored, compiled_ids, compiled_authored, third_present)
		if not bool(to_result["ok"]):
			var to_message := "%s%s." % [prefix, String(to_result["message"])]
			warnings.append(to_message)
			blockers.append(to_message)
			continue
		var from_id := String(from_result["id"])
		var to_id := String(to_result["id"])
		if from_id == to_id:
			var self_message := "%s'%s' cannot be linked to themselves." % [prefix, from_id]
			warnings.append(self_message)
			blockers.append(self_message)
			continue
		if kind == "caregiver":
			var caregiver_stage := String(residents[from_id]["lifeStage"])
			var dependent_stage := String(residents[to_id]["lifeStage"])
			if not (caregiver_stage in ["adult", "elder"]) or not (dependent_stage in ["child", "teen"]):
				var stage_message := "%scaregiver links need an adult or elder caregiver and a child or teen dependant; %s is %s and %s is %s." % [
					prefix, _family_resident_label(residents[from_id]), caregiver_stage,
					_family_resident_label(residents[to_id]), dependent_stage]
				warnings.append(stage_message)
				blockers.append(stage_message)
				continue
		var fact_key := _family_fact_key(from_id, kind, to_id)
		if fact_index.has(fact_key):
			var earlier: Dictionary = fact_index[fact_key]
			var duplicate_message := ""
			if bool(earlier.get("builtin", false)):
				duplicate_message = "%sduplicates the built-in %s tie (%s). Built-in ties stay in the simulation; remove this duplicate." % [
					prefix, kind, _family_fact_text(earlier)]
			else:
				duplicate_message = "%sduplicates an earlier %s tie (%s); store one fact, not two." % [
					prefix, kind, _family_fact_text(earlier)]
			warnings.append(duplicate_message)
			blockers.append(duplicate_message)
			continue
		if kind in ["parent", "grandparent"] and _family_reachable(graph, to_id, from_id):
			var cycle_message := "%screates an ancestry cycle: '%s' is already an ancestor of '%s', so '%s' cannot also be a %s of '%s'." % [
				prefix, to_id, from_id, from_id, kind, to_id]
			warnings.append(cycle_message)
			blockers.append(cycle_message)
			continue
		var conflict := _family_role_conflict(from_id, kind, to_id, graph, pair_facts)
		if not conflict.is_empty():
			var conflict_message := "%sincompatible roles: %s." % [prefix, conflict]
			warnings.append(conflict_message)
			blockers.append(conflict_message)
			continue
		var fact := {"from": from_id, "kind": kind, "to": to_id, "builtin": false, "slot": slot}
		_family_record_fact(fact, graph, pair_facts, fact_index)
		accepted_facts.append(fact)
		ties.append({"fromId": from_id, "kind": kind, "toId": to_id})

	# Advisory review notes for authored ages and dependants without a local
	# caregiver. They never block play or export and never assign anyone a role.
	for resident_key in residents.keys():
		var info: Dictionary = residents[resident_key]
		if bool(info.get("builtin", false)):
			continue
		var resident_age := int(info["age"])
		if resident_age <= 0:
			continue
		var stage := String(info["lifeStage"])
		var typical := true
		match stage:
			"child":
				typical = resident_age <= 12
			"teen":
				typical = resident_age >= 13 and resident_age <= 17
			"adult":
				typical = resident_age >= 18 and resident_age <= 64
			"elder":
				typical = resident_age >= 65
		if not typical:
			warnings.append("Review resident %s: age %d is unusual for life stage '%s'." % [
				_family_resident_label(info), resident_age, stage])
	for raw_fact in accepted_facts:
		var fact: Dictionary = raw_fact
		if bool(fact.get("builtin", false)):
			continue
		var kind := String(fact["kind"])
		if not (kind in ["parent", "grandparent"]):
			continue
		var from_info: Dictionary = residents[String(fact["from"])]
		var to_info: Dictionary = residents[String(fact["to"])]
		var from_age := int(from_info["age"])
		var to_age := int(to_info["age"])
		if from_age <= 0 or to_age <= 0:
			continue
		var age_message := ""
		if kind == "parent" and from_age - to_age < MIN_PARENT_AGE_GAP:
			age_message = "Family tie %d looks implausibly aged: parent %s (age %d) should be at least %d years older than child %s (age %d). Review the authored ages." % [
				int(fact["slot"]), _family_resident_label(from_info), from_age, MIN_PARENT_AGE_GAP, _family_resident_label(to_info), to_age]
		elif kind == "grandparent" and from_age - to_age < MIN_GRANDPARENT_AGE_GAP:
			age_message = "Family tie %d looks implausibly aged: grandparent %s (age %d) should be at least %d years older than grandchild %s (age %d). Review the authored ages." % [
				int(fact["slot"]), _family_resident_label(from_info), from_age, MIN_GRANDPARENT_AGE_GAP, _family_resident_label(to_info), to_age]
		if not age_message.is_empty():
			warnings.append(age_message)

	var local_caregivers := {}
	for raw_fact in accepted_facts:
		var fact: Dictionary = raw_fact
		if String(fact["kind"]) != "caregiver":
			continue
		var caregiver_info: Dictionary = residents.get(String(fact["from"]), {})
		var dependent_info: Dictionary = residents.get(String(fact["to"]), {})
		if caregiver_info.is_empty() or dependent_info.is_empty():
			continue
		if String(caregiver_info["roomId"]) == String(dependent_info["roomId"]):
			local_caregivers[String(fact["to"])] = true
	for resident_key in residents.keys():
		var info: Dictionary = residents[resident_key]
		var stage := String(info["lifeStage"])
		if stage in ["child", "teen"] and not local_caregivers.has(String(resident_key)):
			warnings.append("Dependent %s in '%s' has no caregiver in the same home. Add a Caregiver tie if wanted; no adult is assigned automatically." % [
				_family_resident_label(info), String(info["roomId"])])
	return {"ties": ties, "warnings": warnings, "blockers": blockers,
		"facts": accepted_facts, "people": residents, "raw_counts": raw_authored}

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

# --- Outdoor objects (direct Town children) ---------------------------------

func _rects_overlap(a: Vector2i, aw: int, ah: int, b: Vector2i, bw: int, bh: int) -> bool:
	return a.x < b.x + bw and a.x + aw > b.x and a.y < b.y + bh and a.y + ah > b.y

func _object_slugify(text: String) -> String:
	var out := ""
	for index in text.length():
		var code := text.unicode_at(index)
		if code >= 65 and code <= 90:
			var previous := text.unicode_at(index - 1) if index > 0 else 0
			var previous_is_lower_or_digit := (previous >= 97 and previous <= 122) or (previous >= 48 and previous <= 57)
			if previous_is_lower_or_digit and not out.is_empty() and not out.ends_with("_"):
				out += "_"
			out += char(code + 32)
		elif code >= 97 and code <= 122:
			out += char(code)
		elif code >= 48 and code <= 57:
			out += char(code)
		elif not out.is_empty() and not out.ends_with("_"):
			out += "_"
	out = out.strip_edges().trim_prefix("_").trim_suffix("_")
	while out.contains("__"):
		out = out.replace("__", "_")
	if out.is_empty():
		return ""
	var digit_start := out.length()
	while digit_start > 0 and out.unicode_at(digit_start - 1) >= 48 and out.unicode_at(digit_start - 1) <= 57:
		digit_start -= 1
	if digit_start > 0 and digit_start < out.length() and out.unicode_at(digit_start - 1) != 95:
		out = out.substr(0, digit_start) + "_" + out.substr(digit_start)
	return out

func _outdoor_base_object_id(item: Node2D, kind: String) -> String:
	var explicit := String(item.get("object_id")).strip_edges()
	if not explicit.is_empty():
		return explicit if explicit == kind or explicit.begins_with(kind + "_") else kind + "_" + _object_slugify(explicit)
	var raw := String(item.name)
	if raw.begins_with("@"):
		return kind
	var slug := _object_slugify(raw)
	if slug.is_empty():
		return kind
	if slug == kind:
		return slug
	if slug.begins_with(kind + "_") and slug.substr(kind.length() + 1).is_valid_int():
		return slug
	return kind

func _outdoor_ground_ok(cell: Vector2i) -> bool:
	if not has_node("Ground") or not has_node("Garden"):
		return true
	var ground := get_node_or_null("Ground") as TileMapLayer
	var garden := get_node_or_null("Garden") as TileMapLayer
	if ground == null or garden == null:
		return true
	# Painted cells extend the measured bounds by definition. Avoid scanning
	# every terrain tile for every candidate approach on a large island.
	var material: int = ground.get_cell_atlas_coords(cell).x
	var plant: int = garden.get_cell_atlas_coords(cell).x
	if material < 0 and plant < 0 and not Rect2i(Vector2i.ZERO, map_size).has_point(cell):
		return false
	if material == 3:
		return false
	if plant in [0, 1]:
		return false
	return true

func _outdoor_port_free(point: Vector2i, footprint_rects: Array[Dictionary], used_ports: Dictionary) -> bool:
	if used_ports.has(point):
		return false
	for rect in footprint_rects:
		var cell: Vector2i = rect["cell"]
		if point.x >= cell.x and point.y >= cell.y and point.x < cell.x + int(rect["width"]) and point.y < cell.y + int(rect["height"]):
			return false
	return _outdoor_ground_ok(point)

func _auto_outdoor_port(record: Dictionary, footprint_rects: Array[Dictionary], used_ports: Dictionary) -> Vector2i:
	var cell: Vector2i = record["cell"]
	var width := int(record["width"])
	var height := int(record["height"])
	for x in range(cell.x, cell.x + width):
		var below := Vector2i(x, cell.y + height)
		if _outdoor_port_free(below, footprint_rects, used_ports):
			return below
	for y in range(cell.y, cell.y + height):
		var left := Vector2i(cell.x - 1, y)
		if _outdoor_port_free(left, footprint_rects, used_ports):
			return left
	for y in range(cell.y, cell.y + height):
		var right := Vector2i(cell.x + width, y)
		if _outdoor_port_free(right, footprint_rects, used_ports):
			return right
	for x in range(cell.x, cell.x + width):
		var above := Vector2i(x, cell.y - 1)
		if _outdoor_port_free(above, footprint_rects, used_ports):
			return above
	return OUTDOOR_NO_PORT

func _build_outdoor_layout() -> Dictionary:
	var warnings := PackedStringArray()
	var records: Array[Dictionary] = []
	var used_ids := {}
	for raw in outdoor_objects():
		var item := raw as Node2D
		var item_warnings := PackedStringArray()
		var type_index := int(item.get("furniture_type"))
		if type_index < 0 or type_index >= OUTDOOR_OBJECT.KIND_ORDER.size():
			var kind_message := "Outdoor object '%s' has an unknown furniture type; treating it as a bed." % item.name
			item_warnings.append(kind_message)
			warnings.append(kind_message)
			type_index = 0
		var kind: String = OUTDOOR_OBJECT.KIND_ORDER[type_index]
		var definition: Dictionary = OUTDOOR_OBJECT.FURNITURE[kind]
		var facing_value := posmod(int(item.get("facing")), 4)
		var width := int(definition["width"])
		var height := int(definition["height"])
		if facing_value % 2 == 1:
			var swap := width
			width = height
			height = swap
		var base_id := _outdoor_base_object_id(item, kind)
		var unique := base_id
		var suffix := 2
		while used_ids.has(unique):
			unique = "%s_%d" % [base_id, suffix]
			suffix += 1
		if unique != base_id:
			var id_message := "Outdoor object '%s' shares the ID '%s'; outdoorObjects uses '%s' instead." % [item.name, base_id, unique]
			item_warnings.append(id_message)
			warnings.append(id_message)
		used_ids[unique] = true
		var offset_value := OUTDOOR_AUTO_OFFSET
		var raw_offset: Variant = item.get("interaction_offset")
		if raw_offset is Vector2i:
			offset_value = raw_offset as Vector2i
		records.append({
			"node": item,
			"id": unique,
			"kind": kind,
			"cell": Vector2i(roundi(item.position.x / float(CELL_PX)), roundi(item.position.y / float(CELL_PX))),
			"width": width,
			"height": height,
			"facing": facing_value,
			"label": String(item.get("object_label")).strip_edges(),
			"offset": offset_value,
			"exported": false,
			"port": Vector2i(-1, -1),
			"port_custom": false,
			"port_fallback": false,
			"port_placeholder": false,
			"item_warnings": item_warnings,
		})

	var building_rects: Array[Dictionary] = []
	for house in cottages():
		if not (house is Node2D) or not house.has_method("origin_cell") or not house.has_method("footprint_size"):
			continue
		var origin_cell: Vector2i = house.call("origin_cell")
		var footprint: Vector2i = house.call("footprint_size")
		building_rects.append({"cell": origin_cell, "width": footprint.x, "height": footprint.y, "name": "cottage '%s'" % house.name})

	var accepted: Array[Dictionary] = []
	for record in records:
		var cell: Vector2i = record["cell"]
		var width := int(record["width"])
		var height := int(record["height"])
		var reason := ""
		for building in building_rects:
			var building_cell: Vector2i = building["cell"]
			if _rects_overlap(cell, width, height, building_cell, int(building["width"]), int(building["height"])):
				reason = "overlaps %s" % building["name"]
				break
		if reason.is_empty():
			for other in accepted:
				var other_cell: Vector2i = other["cell"]
				if _rects_overlap(cell, width, height, other_cell, int(other["width"]), int(other["height"])):
					reason = "overlaps outdoor object '%s'" % other["id"]
					break
		if not reason.is_empty():
			var overlap_message := "Outdoor object '%s' %s and is left out of outdoorObjects until it is moved." % [record["id"], reason]
			record["item_warnings"].append(overlap_message)
			warnings.append(overlap_message)
			continue
		record["exported"] = true
		accepted.append(record)

	var footprint_rects: Array[Dictionary] = []
	for building in building_rects:
		footprint_rects.append({"cell": building["cell"], "width": building["width"], "height": building["height"]})
	for record in accepted:
		footprint_rects.append({"cell": record["cell"], "width": record["width"], "height": record["height"]})

	var used_ports := {}
	for record in accepted:
		if String(record["kind"]) == "partition":
			record["port"] = record["cell"]
			record["port_custom"] = false
			record["port_fallback"] = false
			record["port_placeholder"] = false
			continue
		var cell: Vector2i = record["cell"]
		var offset: Vector2i = record["offset"]
		var port := OUTDOOR_NO_PORT
		var has_port := false
		if offset != OUTDOOR_AUTO_OFFSET:
			var candidate: Vector2i = cell + offset
			var closest := Vector2i(clampi(offset.x, 0, int(record["width"]) - 1), clampi(offset.y, 0, int(record["height"]) - 1))
			if (offset - closest).length_squared() == 1 and _outdoor_port_free(candidate, footprint_rects, used_ports):
				port = candidate
				has_port = true
				record["port_custom"] = true
			elif (offset - closest).length_squared() == 1 and record.kind in OUTDOOR_OBJECT.OBJECT_ART.FRONT_ACCESS:
				record.port = cell
				record.port_placeholder = true
				var message := "The front of '%s' is blocked. Turn it or clear its approach to use it." % record.id
				record.item_warnings.append(message)
				warnings.append(message)
				continue
			else:
				record["port_fallback"] = true
				var fallback_message := "Outdoor object '%s' needs a free adjacent ground cell; outdoorObjects uses an automatic point instead." % record["id"]
				record["item_warnings"].append(fallback_message)
				warnings.append(fallback_message)
		if not has_port:
			port = _auto_outdoor_port(record, footprint_rects, used_ports)
			has_port = port != OUTDOOR_NO_PORT
		if not has_port:
			record["port"] = cell
			record["port_custom"] = false
			record["port_fallback"] = true
			record["port_placeholder"] = true
			var placeholder_message := "Outdoor object '%s' has no free adjacent interaction cell; outdoorObjects exports its own cell as a placeholder so it stays in place." % record["id"]
			record["item_warnings"].append(placeholder_message)
			warnings.append(placeholder_message)
			continue
		record["port"] = port
		used_ports[port] = true
	return {"records": records, "warnings": warnings}

func outdoor_warnings() -> PackedStringArray:
	return _build_outdoor_layout()["warnings"]

func _outdoor_warnings_for(item: Node) -> PackedStringArray:
	for raw_record in _build_outdoor_layout()["records"]:
		var record: Dictionary = raw_record
		if record["node"] == item:
			return record["item_warnings"]
	return PackedStringArray()

func _outdoor_item_port_placeholder(item: Node) -> bool:
	for raw_record in _build_outdoor_layout()["records"]:
		var record: Dictionary = raw_record
		if record["node"] == item:
			return bool(record.get("port_placeholder", false))
	return false

func _destination_entries(origin: Vector2i) -> Array:
	if not ResourceLoader.exists(DESTINATION_SCRIPT_PATH):
		return []
	var script_resource: Variant = load(DESTINATION_SCRIPT_PATH)
	if script_resource == null:
		return []
	var entries_value: Variant = script_resource.entries(self, origin)
	return entries_value if entries_value is Array else []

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
	var result := {"ground": ground, "props": props, "spawn": _point(player_start - origin), "beach": _point(aki_shore - origin),
		"cottages": sites, "interiors": interiors}
	# Outdoor objects are direct Town children rebased to the normalized grid.
	var outdoor := []
	for raw_record in _build_outdoor_layout()["records"]:
		var record: Dictionary = raw_record
		if not bool(record.get("exported", false)):
			continue
		var cell: Vector2i = record["cell"]
		var port: Vector2i = record["port"]
		var entry := {
			"id": String(record["id"]),
			"position": _point(cell - origin),
			"interactionPoint": _point(port - origin),
			"width": int(record["width"]),
			"height": int(record["height"]),
		}
		var facing_value := int(record.get("facing", 0))
		if facing_value != 0:
			entry["facing"] = facing_value
		var label := String(record.get("label", "")).strip_edges()
		if not label.is_empty():
			entry["label"] = label
		outdoor.append(entry)
	if not outdoor.is_empty():
		result["outdoorObjects"] = outdoor
	# The key is omitted entirely when no extra cottage has residents, so the
	# stock town exports exactly as before.
	var household := _household_report()
	var authored: Array = household["entries"]
	if not authored.is_empty():
		result["households"] = authored
	var family := _family_report(authored)
	if not family["ties"].is_empty():
		result["familyTies"] = family["ties"]
	var seed_value := _population_seed_value()
	if seed_value != 0:
		result["populationSeed"] = seed_value
	var destinations := _destination_entries(origin)
	if not destinations.is_empty():
		result["destinations"] = destinations
	return result
