@tool
extends TileMapLayer
## A secondary brush for small, non-blocking scenery. Ground and Garden still
## determine walking; greenery can overlap their cells without replacing them.
const SHEET := preload("res://assets/original/seaside/ornaments.png")
var _sprites := {}
var _last := PackedByteArray()
var _timer := 0.0
var _depth_offset := 0

func _ready() -> void:
	set_process(Engine.is_editor_hint())
	refresh()

func _process(delta: float) -> void:
	_timer -= delta
	if _timer <= 0.0:
		_timer = .08
		if _last != tile_map_data:
			refresh()

func set_depth_offset(pixels: int) -> void:
	if _depth_offset != pixels:
		_depth_offset = pixels
		refresh()

func refresh() -> void:
	_last = tile_map_data
	for cell in _sprites.keys():
		if get_cell_source_id(cell) < 0:
			_sprites[cell].queue_free()
			_sprites.erase(cell)
	for cell in get_used_cells():
		var sprite: Sprite2D = _sprites.get(cell)
		if sprite == null:
			sprite = Sprite2D.new()
			sprite.texture = SHEET
			sprite.region_enabled = true
			sprite.centered = false
			sprite.scale = Vector2(2, 2)
			sprite.position = map_to_local(cell) - Vector2(64,144)
			add_child(sprite)
			_sprites[cell] = sprite
		sprite.z_index = clampi((int(map_to_local(cell).y) + _depth_offset) >> 3, 0, 4095)
		sprite.region_rect = Rect2(get_cell_atlas_coords(cell) * Vector2i(64,80), Vector2i(64,80))
