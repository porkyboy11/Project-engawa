"""Compose six paintable examples and render the same arrangements for the guide."""

from base64 import b64encode
from random import Random
from struct import pack

from PIL import Image, ImageDraw, ImageFont


# Each painted region starts with the first floor, then overlays the listed
# rectangles. Object coordinates are the same grid cells used in Godot.
PANELS = (
    ('Shrine approach', 'Fresh grass', (
        ('Courtyard gravel', 4, 0, 7, 9), ('Shrine flagstones', 6, 6, 3, 8),
    ), (
        ('Cherry blossom', 2, 6), ('Worship hall', 7, 9), ('Coastal pine', 12, 6),
        ('Temizuya pavilion', 2, 10), ('Ema rack', 12, 10), ('Vermilion torii', 7, 13),
        ('Stone lantern', 3, 12), ('Stone lantern', 11, 12), ('Fox statue, left', 4, 10),
        ('Fox statue, right', 10, 10), ('Red wildflowers', 12, 12), ('Offering box', 7, 10),
    )),
    ('Fishing harbour', 'Harbour water', (
        ('Dry coastal sand', 0, 0, 5, 14), ('Wet coastal sand', 4, 0, 1, 14),
        ('Pier boards', 3, 6, 7, 2), ('Beach boards', 0, 6, 4, 2),
    ), (
        ('Beach grass', 1, 2), ('Red beach parasol', 2, 4), ('Rowboat', 7, 4),
        ('Fishing boat', 10, 10), ('Jetty landing', 9, 7), ('Float buoys', 12, 11),
        ('Fish crate', 4, 7), ('Fishing net', 6, 6), ('Shell scatter', 3, 11),
        ('Driftwood', 1, 9), ('Beach grass', 2, 12),
    )),
    ('Market street', 'Courtyard gravel', (
        ('Brick pavement', 0, 7, 14, 7), ('Shrine flagstones', 0, 8, 14, 1),
    ), (
        ('Izakaya', 8, 6), ('Cherry blossom', 2, 6), ('Post box', 3, 7),
        ('Vending machine', 1, 9), ('Produce stall', 4, 11), ('Fish stall', 10, 11),
        ('Wooden bench', 7, 12), ('Festival banner', 12, 13), ('Fruit crate', 2, 13),
        ('Sandwich board', 8, 8), ('Blue planter', 5, 7),
    )),
    ('Woodland crossing', 'Forest duff', (
        ('Stream shallows', 6, 0, 3, 14), ('River cobbles', 5, 0, 1, 14),
        ('River cobbles', 9, 0, 1, 14), ('Autumn litter', 1, 3, 4, 6),
        ('Cinder footpath', 0, 9, 6, 1), ('Cinder footpath', 9, 9, 5, 1),
    ), (
        ('Autumn maple', 3, 6), ('Valley pine', 11, 7), ('Stepping stones', 7, 9),
        ('Stepping stones', 8, 9), ('Bamboo grove', 2, 13), ('Trail signpost', 4, 9),
        ('Woodland mushrooms', 4, 12), ('Mossy boulder', 11, 9), ('Mossy log', 11, 12),
        ('Purple hydrangea', 6, 13), ('Leaf litter scatter', 3, 7), ('River reeds', 9, 12),
    )),
    ('Rice terraces', 'Fresh grass', (
        ('Garden furrows', 0, 7, 5, 6), ('Rice paddy water', 7, 7, 5, 6),
        ('Courtyard gravel', 5, 6, 2, 8), ('Cinder footpath', 12, 5, 2, 9),
    ), (
        ('Thatched farmhouse', 6, 7), ('Roofed well', 2, 7), ('Low stone wall', 1, 9),
        ('Pumpkin patch', 2, 10), ('Cabbage patch', 4, 10), ('Daikon patch', 2, 12),
        ('Tomato patch', 4, 12), ('Scarecrow', 12, 9), ('Ripe rice', 8, 8),
        ('Ripe rice', 10, 8), ('Green rice', 8, 10), ('Green rice', 10, 10),
        ('Rice seedlings', 8, 12), ('Rice seedlings', 10, 12), ('Harvest bales', 12, 12),
    )),
    ('Home and teahouse', 'Cedar boards', (
        ('Tatami mats', 0, 4, 8, 9), ('Tea-green tile', 9, 0, 5, 6), ('Blond boards', 8, 6, 6, 8),
    ), (
        ('Pantry shelves', 1, 3), ('Empty bookcase', 4, 3), ('Shoji folding screen', 6, 5),
        ('Kitchen sink', 9, 4), ('Two-ring stove', 11, 4), ('Kitchen counter', 12, 6),
        ('Round low table', 5, 8), ('Tea set', 5, 7), ('Bonsai', 7, 7),
        ('Red cushion', 3, 9), ('Indigo cushion', 6, 9), ('Indigo futon', 1, 9),
        ('Floor lamp', 1, 7), ('Andon lamp', 7, 10), ('Woven rug', 10, 10), ('Sake set', 11, 9),
    )),
)
WIDTH, HEIGHT = 14, 14
STEP_X, STEP_Y = 15, 16


def tile_bytes(records):
    # Godot 4.8 TileMapLayer format 0: header + position, source, atlas, alternative.
    data = pack('<H', 0) + b''.join(pack('<6h', *tile) for tile in records)
    return b64encode(data).decode('ascii')


def build_showcase(groups, surfaces, art, floors, world, preview_path):
    indices = {entry[0]: (source, i%5, i//5) for source, (_, _, entries) in enumerate(groups)
               for i, entry in enumerate(entries)}
    floor_index = {entry[0]: i for i, entry in enumerate(surfaces)}
    rng = Random(246)
    floor_strokes, props, details, titles = [], [], [], []
    preview = Image.new('RGB', (3*STEP_X*16, 2*STEP_Y*16), '#20292d')
    draw = ImageDraw.Draw(preview)
    label = ImageFont.load_default(size=14)
    for i, (name, base, patches, assets) in enumerate(PANELS):
        left, top = i%3*STEP_X, i//3*STEP_Y+1
        titles.append((name, left, top))
        draw.text((left*16+4, top*16-2), name, fill='#f4e6c8', anchor='ld', font=label)
        kinds = {(x, y): base for y in range(HEIGHT) for x in range(WIDTH)}
        for key, x, y, w, h in patches:
            for dy in range(y, y+h):
                for dx in range(x, x+w):
                    kinds[dx, dy] = key
        for (x, y), key in kinds.items():
            row, variant = floor_index[key], rng.randrange(4)
            floor_strokes.append((left+x, top+y, 0, variant, row, 0))
            tile = floors.crop((variant*16, row*16, variant*16+16, row*16+16))
            preview.paste(tile, ((left+x)*16, (top+y)*16))
        occupied = set()
        furnishings = Image.new('RGBA', (WIDTH*16, HEIGHT*16))
        for key, x, y in sorted(assets, key=lambda entry: entry[2]):
            source, u, v = indices[key]
            layer = details if (x, y) in occupied else props
            layer.append((left+x, top+y, source, u, v, 0))
            occupied.add((x, y))
            image = art[key]
            furnishings.alpha_composite(image, (x*16+8-96, y*16+8-160))
        preview.paste(furnishings, (left*16, top*16), furnishings)
    preview.resize((preview.width*2, preview.height*2), Image.Resampling.NEAREST).save(preview_path, optimize=True)

    save_scene(world/'locale_showcase.tscn', floor_strokes, props, details, titles, (704, 493), .53)
    flowering_grove(world, indices, floor_index, art, floors, preview_path)
    hillside_lane(world, indices, floor_index, art, floors, preview_path)


def save_scene(path, floor_strokes, props, details, titles, center, zoom):
    scene = [
        '[gd_scene format=4]', '',
        '[ext_resource type="TileSet" path="res://world/art/locale_surfaces.tres" id="1"]',
        '[ext_resource type="TileSet" path="res://world/art/locale_scenery.tres" id="2"]',
        '[ext_resource type="Script" path="res://world/art/locale_scenery.gd" id="3"]', '',
        '[node name="LocaleShowcase" type="Node2D"]', '',
        '[node name="Camera2D" type="Camera2D" parent="."]',
        f'position = Vector2{center}', f'zoom = Vector2({zoom}, {zoom})', '',
    ]
    for layer, tiles in [('Surfaces', floor_strokes), ('Scenery', props), ('Details', details)]:
        scene += [f'[node name="{layer}" type="TileMapLayer" parent="."]',
                  f'tile_map_data = PackedByteArray("{tile_bytes(tiles)}")',
                  'collision_enabled = false', 'navigation_enabled = false']
        if layer == 'Surfaces':
            scene += ['z_index = -5', 'scale = Vector2(2, 2)', 'tile_set = ExtResource("1")', '']
        else:
            scene += ['self_modulate = Color(1, 1, 1, 0)', 'tile_set = ExtResource("2")',
                      'script = ExtResource("3")', '']
    for name, left, top in titles:
        scene += [f'[node name="{name.title().replace(" ", "")}" type="Label" parent="."]',
                  f'offset_left = {left*32+6}.0', f'offset_top = {top*32-31}.0',
                  'mouse_filter = 2', 'theme_override_colors/font_color = Color(0.96, 0.90, 0.78, 1)',
                  'theme_override_font_sizes/font_size = 22', f'text = "{name}"', '']
    path.write_text('\n'.join(scene), encoding='utf-8')


def flowering_grove(world, indices, floor_index, art, floors, preview_path):
    """A walk through the planting palette, with space for a winding trail."""
    rng = Random(46)
    width, height = 32, 19
    image = Image.new('RGBA', (width*16, height*16))
    strokes, props, details = [], [], []
    trail = [19, 19, 19, 19, 19, 18, 18, 17, 16, 15, 14, 14, 13, 13, 14, 14, 15, 16, 16]
    for y in range(height):
        for x in range(width):
            distance = min(x, y, width-x, height-y)
            ground = 'Forest duff' if distance < 3 else 'Moss garden'
            if abs(x-trail[y]) <= 2:
                ground = 'Clover lawn'
            row, col = floor_index[ground], rng.randrange(4)
            strokes.append((x, y, 0, col, row, 0))
            image.paste(floors.crop((col*16, row*16, col*16+16, row*16+16)), (x*16, y*16))

    planting = [
        ('Valley pine', 1, 5), ('Summer oak', 5, 4), ('Mountain maple', 10, 4),
        ('Coastal pine', 14, 4), ('Stone stair', 19, 3), ('Summer oak', 24, 4),
        ('Japanese black pine', 29, 5), ('Vermilion torii', 19, 6),
        ('Old hill cherry', 6, 8), ('Flowering plum', 12, 7),
        ('Weeping cherry', 24, 8), ('Coastal pine', 30, 9),
        ('Stone lantern', 16, 7), ('Stone lantern', 21, 7),
        ('Cherry blossom', 3, 12), ('Mountain hydrangea', 7, 10),
        ('Weeping willow', 30, 14), ('Wisteria cascade', 5, 17),
        ('Old hill cherry', 21, 15), ('Flowering plum', 26, 17),
        ('Stone lantern', 11, 14), ('Stone lantern', 16, 14),
        ('Rain hydrangea', 9, 16), ('Mossy boulder', 26, 11),
        ('White azalea', 10, 10), ('Shore iris', 9, 11), ('Lupines', 22, 10),
        ('Camellia', 28, 13), ('Silver susuki', 18, 16),
        ('Goldenrod', 1, 16), ('Japanese black pine', 0, 18),
        ('Mossy boulder', 1, 8), ('Mountain hydrangea', 28, 15),
    ]
    for y in range(4, height):
        planting.append(('Stepping stones', trail[y], y))
    occupied = {(x, y) for _, x, y in planting}
    for _ in range(89):
        x, y = rng.randrange(width), rng.randrange(4, height)
        if (x, y) in occupied or abs(x-trail[y]) < 2:
            continue
        occupied.add((x, y))
        kind = rng.choice(['Lady fern', 'Blue hosta', 'Oxeye daisies', 'Lady fern',
                           'April violets', 'Lady fern', 'Creeping buttercup', 'Copper sedge'])
        planting.append((kind, x, y))
    for x, y in [(7, 8), (9, 9), (12, 8), (18, 9), (23, 9), (25, 8),
                 (5, 13), (19, 15), (21, 16), (23, 15), (26, 17), (14, 16)]:
        planting.append(('Blossom drift', x, y))
    paint_objects(planting, indices, props, details, image, art)
    save_scene(world/'flowering_grove.tscn', strokes, props, details, [], (512, 304), .88)
    image.resize((width*48, height*48), Image.Resampling.NEAREST).save(
        preview_path.with_name('flowering-grove.png'))


def paint_objects(planting, indices, props, details, image, art):
    occupied = set()
    for key, x, y in sorted(planting, key=lambda item: item[2]):
        source, u, v = indices[key]
        layer = details if (x, y) in occupied else props
        occupied.add((x, y))
        layer.append((x, y, source, u, v, 0))
        image.alpha_composite(art[key], (x*16+8-96, y*16+8-160))


def hillside_lane(world, indices, floor_index, art, floors, preview_path):
    width, height = 42, 19
    image = Image.new('RGBA', (width*16, height*16))
    rng = Random(344)
    strokes, props, details = [], [], []
    for y in range(height):
        for x in range(width):
            ground = 'Forest duff' if y < 5 else 'Fresh grass'
            if x > 26 or y > 15:
                ground = 'Moss garden'
            if y in (14, 15) or (y >= 10 and y < 14 and x in (6, 7, 8, 19, 20, 21)):
                ground = 'Courtyard gravel'
            if 33 <= x <= 35 and y >= 9:
                ground = 'Shrine flagstones'
            row, col = floor_index[ground], rng.randrange(4)
            strokes.append((x, y, 0, col, row, 0))
            image.paste(floors.crop((col*16, row*16, col*16+16, row*16+16)), (x*16, y*16))

    planting = [
        ('Harbour cottage', 7, 11), ('Cedar cottage', 20, 11),
        ('Worship hall', 34, 10), ('Vermilion torii', 34, 17),
        ('Stone lantern', 30, 16), ('Stone lantern', 37, 16),
        ('Fox statue, left', 32, 12), ('Fox statue, right', 36, 12),
        ('Offering box', 34, 11), ('Ema rack', 40, 12),
        ('Temizuya pavilion', 28, 13), ('Stone torii', 13, 15),
        ('Flowering plum', 14, 10), ('Weeping cherry', 27, 10),
        ('Cherry blossom', 1, 11), ('Old hill cherry', 41, 9),
        ('Post box', 9, 14), ('Wooden bench', 16, 13), ('Paper lantern post', 24, 15),
        ('Trail signpost', 11, 17), ('Rain hydrangea', 3, 13), ('Camellia', 5, 13),
        ('Blue planter', 18, 12), ('Fruit crate', 22, 13),
        ('Low stone wall', 1, 13), ('Low stone wall', 25, 13),
        ('Low stone wall', 30, 12), ('Stone water basin', 37, 12),
        ('Japanese black pine', 1, 18), ('Wisteria cascade', 41, 18),
        ('Tea stall', 25, 18), ('Timber fence', 5, 17), ('Timber fence', 7, 17),
        ('Timber fence', 9, 17), ('Timber fence', 17, 17), ('Timber fence', 19, 17),
        ('Timber fence', 21, 17), ('Shore iris', 6, 18), ('Silver susuki', 18, 18),
    ]
    for x in range(0, width, 3):
        species = rng.choice(['Camphor tree', 'Coastal pine', 'Summer oak', 'Valley pine'])
        planting.append((species, x, rng.randint(3, 6)))
    for x in (7, 20):
        for y in (12, 13, 14):
            planting.append(('Stepping stones', x, y))
    for x in (2, 4, 12, 15, 26, 28, 39):
        planting.append(('Blossom drift', x, rng.randint(11, 14)))
    for x in (3, 4, 8, 10, 12, 16, 20, 22, 27, 28, 31, 37, 39):
        plant = rng.choice(['Lady fern', 'Mountain hydrangea', 'White iris', 'Oxeye daisies', 'Pink cosmos'])
        planting.append((plant, x, 18))
    paint_objects(planting, indices, props, details, image, art)
    save_scene(world/'hillside_lane.tscn', strokes, props, details, [], (672, 304), .71)
    image.resize((width*32, height*32), Image.Resampling.NEAREST).save(
        preview_path.with_name('hillside-lane.png'))
