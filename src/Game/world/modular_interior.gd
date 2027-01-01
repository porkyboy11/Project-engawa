@tool
extends RefCounted
## Procedural pixel-art interior shell for a Japanese seaside cottage.
##
## One logical cell is 16 px. The texture is the whole footprint: the floor is
## inset by one wall cell on every side, except for a one-cell south entrance.
## Floor and wall finishes are independent; furniture is intentionally omitted.

const CELL := 16
const MIN_WIDTH := 6
const MAX_WIDTH := 24
const MIN_DEPTH := 6
const MAX_DEPTH := 20
const CACHE_LIMIT := 32

const WOOD := [Color("#4b3338"), Color("#714744"), Color("#a46c50"), Color("#d69a63"), Color("#efc28a")]
const CREAM := [Color("#665052"), Color("#947266"), Color("#c1a58a"), Color("#e3ceb0"), Color("#f4e3bc")]
const PAPER := [Color("#786b69"), Color("#a9998a"), Color("#d0c2ab"), Color("#ede0c8"), Color("#fff2dc")]
const TATAMI := [Color("#575441"), Color("#82775a"), Color("#a6986c"), Color("#bfaf7b"), Color("#dfcea1")]
const DARK_WOOD := [Color("#302c38"), Color("#443644"), Color("#60464b"), Color("#866253"), Color("#b38a68")]
const BEAM := [Color("#392b34"), Color("#5d3a38"), Color("#8b563e"), Color("#bc8055"), Color("#e1ae77")]
const SHADE := Color("#332633")
const GLASS := [Color("#232b37"), Color("#354855"), Color("#507380"), Color("#86a5a2"), Color("#bcc6ab")]

static var _cache: Dictionary = {}
static var _cache_order: Array[String] = []


static func texture(width: int, depth: int, entrance_x: int, floor_style: int, wall_style: int) -> Texture2D:
	width = clampi(width, MIN_WIDTH, MAX_WIDTH)
	depth = clampi(depth, MIN_DEPTH, MAX_DEPTH)
	entrance_x = clampi(entrance_x, 1, width - 2)
	floor_style = posmod(floor_style, 3)
	wall_style = posmod(wall_style, 3)
	var key := "%d:%d:%d:%d:%d" % [width, depth, entrance_x, floor_style, wall_style]
	if _cache.has(key):
		return _cache[key]
	var image := _paint(width, depth, entrance_x, floor_style, wall_style)
	var result := ImageTexture.create_from_image(image)
	_cache[key] = result
	_cache_order.append(key)
	if _cache_order.size() > CACHE_LIMIT:
		_cache.erase(_cache_order.pop_front())
	return result


static func _paint(width: int, depth: int, entrance_x: int, floor_style: int, wall_style: int) -> Image:
	var px_width := width * CELL
	var px_depth := depth * CELL
	var image := Image.create_empty(px_width, px_depth, false, Image.FORMAT_RGBA8)
	image.fill(SHADE)
	var floor_size := Vector2i(px_width - 2 * CELL, px_depth - 2 * CELL)
	var floor_ramp: Array = [WOOD, TATAMI, DARK_WOOD][floor_style]
	_draw_floor(image, floor_size, floor_style, floor_ramp)
	_draw_walls(image, px_width, px_depth, entrance_x * CELL, wall_style)
	return image


static func _draw_floor(image: Image, size: Vector2i, style: int, ramp: Array) -> void:
	if style == 1:
		# Herringbone: every crossing is a T-joint. Scan origins one cell
		# beyond the back/left, so the layout clips to half mats on any edge.
		@warning_ignore("integer_division")
		var cells := size / CELL
		for row in range(-1, cells.y):
			for column in range(-1, cells.x):
				var phase := posmod(column + row, 4)
				if phase == 0 or phase == 2:
					_draw_mat(image, size, Vector2i(column, row) * CELL, phase == 0)
	else:
		for y in size.y:
			var row := floori(y / 8.0)
			var across := y % 8
			var row_light := .14 * sin(row * 7.51)
			for x in size.x:
				var offset := x + row * 17
				var board := floori(offset / 48.0)
				var grain := .14 * sin(.17 * x + across * 2.17 + row * .7)
				grain += .07 * sin(.57 * x + across * 3.27)
				var level := 2.48 + row_light + .13 * sin(board * 4.2) + grain
				if across == 0:
					level -= .83
				elif offset % 48 == 0:
					level -= .66
				elif across == 1:
					level += .44
				image.set_pixel(x + CELL, y + CELL, _tone(ramp, level))

	# Layer short contact shadows against the wall rails.
	for y in size.y:
		var back_shade := .37 * pow(maxf(0.0, 1.0 - y / 10.0), 1.7)
		var front_shade := .23 * maxf(0.0, 1.0 - (size.y - 1 - y) / 5.0)
		for x in size.x:
			var side := mini(x, size.x - 1 - x)
			var side_shade := .37 * pow(maxf(0.0, 1.0 - side / 6.0), 1.8)
			var alpha := 1.0 - (1.0 - back_shade) * (1.0 - side_shade) * (1.0 - front_shade)
			if alpha > 0.0:
				var p := Vector2i(x + CELL, y + CELL)
				image.set_pixelv(p, image.get_pixelv(p).lerp(SHADE, alpha))


static func _draw_mat(image: Image, floor_size: Vector2i, origin: Vector2i, horizontal: bool) -> void:
	var size := Vector2i(2 * CELL, CELL) if horizontal else Vector2i(CELL, 2 * CELL)
	var area := Rect2i(origin, size).intersection(Rect2i(Vector2i.ZERO, floor_size))
	var mat_tone := 2.33 + .16 * sin(origin.x * .43 + origin.y * .29)
	for y in range(area.position.y, area.end.y):
		for x in range(area.position.x, area.end.x):
			var along := x - origin.x if horizontal else y - origin.y
			var across := y - origin.y if horizontal else x - origin.x
			var level := mat_tone + .21 * (along % 2) + .09 * sin(across * 3.8 + along * .34)
			if across == 0 or across == CELL - 1:
				# Muted cloth heri runs only along the long edges.
				level = .76 if along % 3 == 1 else .58
			elif along == 0 or along == 2 * CELL - 1:
				level -= .51
			elif across == 1:
				level += .26
			image.set_pixel(x + CELL, y + CELL, _tone(TATAMI, level))


static func _draw_walls(image: Image, width: int, depth: int, door_x: int, style: int) -> void:
	var trim: Array = DARK_WOOD if style == 2 else BEAM
	var back_ramp: Array = [WOOD, CREAM, PAPER][style]
	var front_y := depth - CELL
	# Two continuous side sight-cuts. Dark outer soles, honeyed top edges,
	# then small inner skirting steps tying into the back and front sills.
	var side_profile := [0.0, .8, 2.7, 3.36, 2.68, 2.45, 2.37, 2.49, 2.4, 2.14, 1.2, 2.05, 1.37, 1.76, .95, .22]
	for side in range(2):
		var left := 0 if side == 0 else width - CELL
		for x in CELL:
			var edge := x if side == 0 else CELL - 1 - x
			for y in range(1, front_y + 1):
				var grain := .09 * sin(y * .37 + x * 2.1) + .05 * sin(y * .94 + x)
				image.set_pixel(left + x, y, _tone(trim, side_profile[edge] + grain - side * .18))

	# Back elevation: tall plaster/cedar/shoji field under a shallow lintel.
	for y in range(2, 13):
		for x in range(CELL, width - CELL):
			var level := 2.69 + .13 * sin(.34 * x + 2.8 * y) - .39 * (1.0 - (y - 2) / 10.0)
			if style == 0 and (y == 5 or y == 10):
				level -= .75
			image.set_pixel(x, y, _tone(back_ramp, level))
	var span := width - 2 * CELL
	var bays := maxi(2, roundi(span / 46.0))
	for bay in bays:
		var left := CELL + roundi(float(bay * span) / bays)
		var right := CELL + roundi(float((bay + 1) * span) / bays)
		if bay % 3 != 0 or bays == 2 or style == 2:
			var window_width := mini(right - left - 9, 37)
			var window_x := left + floori((right - left - window_width) / 2.0)
			_draw_back_window(image, window_x, window_width, trim, style == 2 or bay % 3 == 2)
		if bay > 0:
			_rail(image, Rect2i(left - 2, 1, 4, 13), trim, [.12, 2.47, 1.75, .47], true)
	for x in [CELL - 3, width - CELL - 1]:
		_rail(image, Rect2i(x, 1, 4, 14), trim, [.2, 2.41, 1.58, .47], true)
	_rail(image, Rect2i(0, 0, width, 2), trim, [1.65, .22])
	_rail(image, Rect2i(CELL - 3, 13, span + 6, 3), trim, [2.8, 1.6, .34])

	# A lower cut on the front elevation, with a recessed threshold in the
	# open door bay and the two original clear bottom rows.
	var front_profile := [.4, 1.54, 2.9, 3.1, 2.6, 2.43, 2.38, 2.5, 2.22, 1.14, 1.75, 1.32, 1.51, .86, .65, .12]
	_rail(image, Rect2i(0, front_y, door_x, CELL), trim, front_profile)
	_rail(image, Rect2i(door_x + CELL, front_y, width - door_x - CELL, CELL), trim, front_profile)
	for x in [3, door_x - 4, door_x + CELL, width - 7]:
		_rail(image, Rect2i(x, front_y + 1, 4, 13), trim, [.63, 2.42, 1.8, .48], true)
	var threshold := [1.62, 1.77, 1.54, 1.45, 1.48, 1.34, 1.54, 1.28, 1.12, .68, 1.25, 2.39, 1.53, .35]
	_rail(image, Rect2i(door_x + 1, front_y, CELL - 2, 14), trim, threshold)
	image.fill_rect(Rect2i(door_x, depth - 2, CELL, 2), Color.TRANSPARENT)


static func _draw_back_window(image: Image, left: int, width: int, trim: Array, shoji: bool) -> void:
	var pane: Array = PAPER if shoji else GLASS
	image.fill_rect(Rect2i(left, 2, width, 11), _tone(trim, .3))
	for y in range(4, 11):
		for x in range(2, width - 2):
			var level := 2.69 - (y - 4) * .14 + .28 * sin(x * .28 + y * .5)
			if y == 7 or (x - 2) % 7 == 0:
				image.set_pixel(left + x, y, _tone(trim, 1.3 if shoji else .52))
			else:
				if not shoji and (x + y * 2) % 17 in [4, 5]:
					level += .37
				image.set_pixel(left + x, y, _tone(pane, level))
	_rail(image, Rect2i(left + 1, 3, width - 2, 1), trim, [2.1])
	_rail(image, Rect2i(left - 1, 11, width + 2, 2), trim, [2.91, .74])


static func _rail(image: Image, area: Rect2i, ramp: Array, profile: Array, vertical := false) -> void:
	for y in area.size.y:
		for x in area.size.x:
			var across := x if vertical else y
			var along := y + area.position.y if vertical else x + area.position.x
			var grain := .12 * sin(along * .24 + across * 2.51) + .05 * sin(along * .71)
			image.set_pixelv(area.position + Vector2i(x, y), _tone(ramp, profile[across] + grain))


static func _tone(ramp: Array, level: float) -> Color:
	level = clampf(level, 0.0, 4.0)
	var low := mini(floori(level), 3)
	var base: Color = ramp[low]
	return base.lerp(ramp[low + 1], level - low)
