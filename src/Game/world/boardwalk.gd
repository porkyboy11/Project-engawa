@tool
extends RefCounted
## Water-facing D ground gets a cedar pier treatment; inland decking stays put.

const SOURCE_ID := 3
const D := 5
const W := 3
const TEXTURE := preload("res://assets/original/locales/boardwalk.png")
const DIRS := [Vector2i.UP, Vector2i.RIGHT, Vector2i.DOWN, Vector2i.LEFT]

static func install(palette: TileSet) -> void:
	if palette.has_source(SOURCE_ID):
		return
	var atlas := TileSetAtlasSource.new()
	atlas.texture = TEXTURE
	atlas.texture_region_size = Vector2i(16, 16)
	for water_mask in 16:
		for deck_mask in 16:
			atlas.create_tile(Vector2i(deck_mask, water_mask))
	palette.add_source(atlas, SOURCE_ID)

## True only for decking with water on one of its four cardinal edges.
static func is_waterfront(p: Vector2i, ground: Callable) -> bool:
	if ground.call(p) != D:
		return false
	for direction in DIRS:
		if ground.call(p + direction) == W:
			return true
	return false

## Call after base decking is painted. Atlas coords are deck-neighbour and
## water-neighbour cardinal masks; only D touching water is replaced.
static func paint(layer: TileMapLayer, p: Vector2i, ground: Callable) -> void:
	if not is_waterfront(p, ground):
		return
	var deck_mask := 0
	var water_mask := 0
	for i in 4:
		var material: int = ground.call(p + DIRS[i])
		if material == D:
			deck_mask |= 1 << i
		elif material == W:
			water_mask |= 1 << i
	if water_mask == 0:
		return
	layer.set_cell(p, SOURCE_ID, Vector2i(deck_mask, water_mask))
