@tool
extends TileMapLayer
## Paint swatches occupy one cell. The render sprites share the same base point
## and depth order as plants and people, including when Town rebases the map.

const REGION := Vector2i(192, 176)
const PIVOT := Vector2(96, 160)

var _sprites: Dictionary[Vector2i, Sprite2D] = {}
var _strokes := PackedByteArray()
var _until_check := 0.0
var _depth_offset := 0

func _ready() -> void:
	set_process(Engine.is_editor_hint())
	_refresh()

func _process(delta: float) -> void:
	# The editor doesn't emit changed for every brush stroke and undo.
	_until_check -= delta
	if _until_check <= 0.0:
		_until_check = 0.08
		if _strokes != tile_map_data:
			_refresh()

func set_depth_offset(pixels: int) -> void:
	if _depth_offset == pixels:
		return
	_depth_offset = pixels
	for cell in _sprites:
		_sprites[cell].z_index = _depth(cell)

func _depth(cell: Vector2i) -> int:
	return clampi((int(map_to_local(cell).y) + _depth_offset) >> 3, 0, 4095)

func _refresh() -> void:
	_strokes = tile_map_data
	for cell in _sprites.keys():
		if get_cell_source_id(cell) < 0:
			_sprites[cell].queue_free()
			_sprites.erase(cell)
	if tile_set == null:
		return
	for cell in get_used_cells():
		var source_id := get_cell_source_id(cell)
		if not tile_set.has_source(source_id):
			continue
		var source := tile_set.get_source(source_id) as TileSetAtlasSource
		if source == null or not source.has_meta("artwork"):
			continue
		var texture := source.get_meta("artwork") as Texture2D
		var sprite: Sprite2D = _sprites.get(cell)
		if sprite == null:
			sprite = Sprite2D.new()
			sprite.centered = false
			sprite.region_enabled = true
			sprite.scale = Vector2(2, 2)
			sprite.z_as_relative = false
			sprite.position = map_to_local(cell) - 2 * PIVOT
			sprite.z_index = _depth(cell)
			add_child(sprite)
			_sprites[cell] = sprite
		sprite.texture = texture
		sprite.region_rect = Rect2(get_cell_atlas_coords(cell) * REGION, REGION)
		sprite.flip_h = bool(get_cell_alternative_tile(cell) & TileSetAtlasSource.TRANSFORM_FLIP_H)
