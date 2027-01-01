extends SceneTree
## Checks the standalone drag-and-drop Town Details palette and source artwork.
const SCENE_PATH := "res://world/art/town_details.tscn"
const PALETTE_PATH := "res://world/art/town_details.tres"
const GARDEN_ART := "res://assets/original/locales/engawa_garden.png"
const GARDEN_BRUSHES := "res://assets/original/locales/engawa_garden_brushes.png"
const STREET_ART := "res://assets/original/locales/engawa_street.png"
const STREET_BRUSHES := "res://assets/original/locales/engawa_street_brushes.png"
const GARDEN_LABELS := [
	"Mossy stone lantern", "Stone water basin", "Potted maple",
	"Flowering hydrangea planter", "Timber cosmos planter", "Bamboo screen",
	"Weathered stone steps", "Seaside grasses and rocks",
]
const STREET_LABELS := [
	"Red postbox", "Navy vending machine", "Timber bench", "Lamp post",
	"Bus stop sign", "Timetable shelter", "Parked bicycle", "Noticeboard",
]
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func check_source(tiles: TileSet, source_id: int, art_path: String,
		brush_path: String, labels: Array, label: String) -> void:
	check(tiles.has_source(source_id), "%s source exists" % label)
	if not tiles.has_source(source_id):
		return
	var source := tiles.get_source(source_id) as TileSetAtlasSource
	check(source != null, "%s is an atlas source" % label)
	if source == null:
		return
	check(source.texture_region_size == Vector2i(32, 32), "%s swatches use 32 x 32 cells" % label)
	check(source.has_meta("artwork"), "%s has artwork metadata for locale_scenery.gd" % label)
	if source.has_meta("artwork"):
		var art := source.get_meta("artwork") as Texture2D
		check(art != null and art.get_width() == 1536 and art.get_height() == 176,
			"%s artwork is an eight-slot 192 x 176 atlas" % label)
	check(ResourceLoader.exists(art_path), "%s original art exists" % label)
	check(ResourceLoader.exists(brush_path), "%s 32 x 32 brush sheet exists" % label)
	if ResourceLoader.exists(brush_path):
		var brushes := load(brush_path) as Texture2D
		check(brushes != null and brushes.get_width() == 256 and brushes.get_height() == 32,
			"%s has eight 32 x 32 swatches" % label)
	for column in 8:
		var cell := Vector2i(column, 0)
		check(source.has_tile(cell), "%s tile %d exists" % [label, column])
		if not source.has_tile(cell):
			continue
		var tile := source.get_tile_data(cell, 0)
		check(tile != null and String(tile.get_custom_data("Name")) == labels[column],
			"%s tile %d has its cell label" % [label, column])

func run() -> void:
	check(ResourceLoader.exists(PALETTE_PATH), "Town Details TileSet exists")
	check(ResourceLoader.exists(SCENE_PATH), "Town Details drag-and-drop scene exists")
	check(ResourceLoader.exists(GARDEN_ART), "Garden atlas exists")
	var packed := load(SCENE_PATH) as PackedScene
	check(packed != null, "Town Details scene loads")
	if packed == null:
		quit(1)
		return
	var layer := packed.instantiate() as TileMapLayer
	check(layer != null, "Scene root is a TileMapLayer")
	if layer == null:
		quit(1)
		return
	check(layer.name == "TownDetails", "Scene root has a clear editor name")
	check(layer.get_script() == load("res://world/art/locale_scenery.gd"),
		"Scene reuses locale_scenery.gd artwork rendering")
	var tiles := layer.tile_set
	check(tiles != null and tiles.tile_size == Vector2i(32, 32),
		"The paint grid matches Town's 32-pixel cells")
	check(layer.self_modulate.a == 0 and not layer.collision_enabled and not layer.navigation_enabled,
		"Brush icons are invisible and decoration cannot change movement")
	if tiles != null:
		check_source(tiles, 0, GARDEN_ART, GARDEN_BRUSHES, GARDEN_LABELS, "Garden")
		# A draft art file on disk is not an approved palette entry.
		if tiles.has_source(1):
			check_source(tiles, 1, STREET_ART, STREET_BRUSHES, STREET_LABELS, "Street")
	layer.set_cell(Vector2i(2, 3), 0, Vector2i(2, 0))
	root.add_child(layer)
	await process_frame
	var maple: Sprite2D = layer.get_child(0)
	check(maple.position + Vector2(192, 320) == Vector2(80, 112), "Maple roots align with the cell centre")
	check(maple.texture.resource_path == GARDEN_ART and maple.region_rect.position.x == 384,
		"Use the full artwork instead of the scaled palette swatch")
	layer.free()
	if not failed:
		print("Engawa Town Details palette passed")
	quit(1 if failed else 0)
