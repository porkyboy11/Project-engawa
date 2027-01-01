@tool
extends RefCounted
## Native-pixel exterior for a rectangular footprint. The caller draws this
## at (-8, -16) relative to the footprint, before applying its pixel scale.
## Column overrides are zero-based from the left; doors win, then Solid.

const CELL := 16
const ROOF_BAY := 32
const ROOF_STRIDE := 96
const ROOF_DETAILS_Y := 2820
const FRONT_HEIGHT := 64
const FRONT_PIVOT := 48
const CACHE_CAPACITY := 48

const ROOFS := preload("res://assets/original/locales/modular_exterior_roofs.png")
const FRONTS := preload("res://assets/original/locales/modular_exterior_fronts.png")

static var _roof_image: Image
static var _front_image: Image
static var _textures := {} # Oldest entry first; hits are moved to the end.


static func texture(
	width: int, depth: int, entrance_x: int, roof_style: int, front_style: int,
	window_columns: PackedInt32Array, solid_columns: PackedInt32Array
) -> Texture2D:
	width = clampi(width, 6, 24)
	depth = clampi(depth, 6, 20)
	entrance_x = clampi(entrance_x, 1, width - 2)
	roof_style = roof_style if roof_style >= 0 and roof_style <= 2 else 0
	front_style = front_style if front_style >= 0 and front_style <= 2 else 0
	var windows := 0
	for column in range(width):
		if column == entrance_x or column in solid_columns:
			continue
		var distance := absi(column - entrance_x)
		var default_window := column > 0 and column < width - 1 and distance % 4 in [1, 2]
		if default_window or column in window_columns:
			windows |= 1 << column

	# Use the actual result of the overrides as the key, so duplicate, out-of-
	# range and redundant entries all share the same cached texture.
	var key := "%d/%d/%d/%d/%d/%d" % [width, depth, entrance_x, roof_style, front_style, windows]
	if _textures.has(key):
		var cached: Texture2D = _textures[key]
		_textures.erase(key)
		_textures[key] = cached
		return cached
	if _roof_image == null:
		_roof_image = ROOFS.get_image()
		_front_image = FRONTS.get_image()
		_roof_image.convert(Image.FORMAT_RGBA8)
		_front_image.convert(Image.FORMAT_RGBA8)

	var canvas := Image.create_empty(width * CELL + 16, depth * CELL + 32, false, Image.FORMAT_RGBA8)
	var ground := (depth + 1) * CELL
	var door_center := (entrance_x + 1) * CELL
	_draw_front(canvas, width, ground, entrance_x, front_style * FRONT_HEIGHT, windows)
	_draw_roof(canvas, depth, ground, roof_style * ROOF_STRIDE, door_center)

	var result := ImageTexture.create_from_image(canvas)
	if _textures.size() == CACHE_CAPACITY:
		_textures.erase(_textures.keys()[0])
	_textures[key] = result
	return result


static func _draw_front(canvas: Image, width: int, ground: int, entrance: int, row: int, windows: int) -> void:
	var top := ground - FRONT_PIVOT
	for column in range(width):
		var bay_x := 8 + column * CELL
		var kind := column % 2
		if windows & (1 << column):
			kind = 2 if (column + entrance) % 4 != 0 else 3
		canvas.blit_rect(_front_image, Rect2i(kind * CELL, row, CELL, FRONT_HEIGHT), Vector2i(bay_x, top))

	for x in [6, 8 + width * CELL - 2]:
		canvas.blend_rect(_front_image, Rect2i(107, row, 9, FRONT_HEIGHT), Vector2i(x, top))
	# Planter and ceramic pot at the ends of the veranda leave steps clear,
	# including when the door is one cell away from either end.
	canvas.blend_rect(_front_image, Rect2i(117, row, 20, FRONT_HEIGHT), Vector2i(4, top))
	canvas.blend_rect(_front_image, Rect2i(141, row, 18, FRONT_HEIGHT), Vector2i(width * CELL - 7, top))
	var door_x := (entrance + 1) * CELL
	canvas.blend_rect(_front_image, Rect2i(64, row, CELL, FRONT_HEIGHT), Vector2i(door_x - 8, top))
	canvas.blend_rect(_front_image, Rect2i(81, row, 26, FRONT_HEIGHT), Vector2i(door_x - 13, top))


static func _draw_roof(canvas: Image, depth: int, ground: int, style_x: int, door_center: int) -> void:
	var span := canvas.get_width()
	var height := ground - 36
	var rows_before := depth - 6
	# Heights are 76, 92, ..., 300 px, packed consecutively in the atlas.
	var row := rows_before * (76 + 8 * (rows_before - 1))
	var ridge := mini(30, 15 + rows_before * 2)
	var flue_x := span - 49
	canvas.blend_rect(_roof_image, Rect2i(style_x + 75, ROOF_DETAILS_Y, 15, 29), Vector2i(flue_x, maxi(0, ridge - 25)))
	canvas.blend_rect(_roof_image, Rect2i(style_x, row, ROOF_BAY, height), Vector2i.ZERO)
	for x in range(ROOF_BAY, span - ROOF_BAY, ROOF_BAY):
		var length := mini(ROOF_BAY, span - ROOF_BAY - x)
		canvas.blend_rect(_roof_image, Rect2i(style_x + ROOF_BAY, row, length, height), Vector2i(x, 0))
	canvas.blend_rect(_roof_image, Rect2i(style_x + 2 * ROOF_BAY, row, ROOF_BAY, height), Vector2i(span - ROOF_BAY, 0))

	# Keep the dormer away from the flue and place the little hood immediately
	# above the front door, independently of the roof's centre.
	var dormer_x := clampi(door_center - 18, 25, span - 63)
	var dormer_y := ridge + clampi(9 + rows_before * 4, 9, 50)
	var dormer := Rect2i(style_x, ROOF_DETAILS_Y, 41, 38)
	canvas.blend_rect(_roof_image, dormer, Vector2i(dormer_x, dormer_y))
	if span >= 224:
		var wing_x := span - 75 if dormer_x + 20 < span * 0.5 else 34
		var wing_y := dormer_y + 6 if depth < 11 else ground - 93
		canvas.blend_rect(_roof_image, dormer, Vector2i(wing_x, wing_y))
	canvas.blend_rect(_roof_image, Rect2i(style_x + 40, ROOF_DETAILS_Y + 4, 33, 16), Vector2i(door_center - 16, ground - 46))
