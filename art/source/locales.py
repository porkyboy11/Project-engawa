"""Build Engawa's original locale atlases, Godot palettes and visual catalog.

Run `python art/source/locales.py` from the repository with Pillow installed.
Append to existing groups to preserve the source IDs and coordinates saved by Godot.
"""

from math import ceil
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

import grove
from joinery import finish
from groundcover import MATERIALS, field
from locale_buildings import chapel, cottage, shrine, storefront, torii
from locale_pixels import (BLUE, GOLD, MAPLE, MOSS, PURPLE, RED, REED, SAKURA, SNOW,
                           STONE, TEAL, WOOD, Pixels)
from locale_showcase import build_showcase
from locale_scenery import (bamboo, beach_find, bench, boat, crate, crop, dock, fallen_log,
                            farm_prop, fence, festive, fountain, ground_plant, kettle,
                            kitchen_fit, lamp, lantern_post, net, offering_box, picnic,
                            postbox, potted, rice, rocks, screen, shelving, sign, stairs,
                            stall, statue, table, tablet_rack, textile, umbrella, vending)
from locale_surfaces import SURFACES, surface


ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'src/Game/assets/original/locales'
RES = 'res://assets/original/locales'
WORLD = ROOT / 'src/Game/world/art'
SIZE = (192, 176)
PIVOT = (96, 160)
COLUMNS = 5

# Every row is (display name, drawing function, arguments). The order is also
# the Godot source/atlas mapping and is intentionally independent of filenames.
GROUPS = (
    ('buildings', 'Cottages and town buildings', (
        ('Harbour cottage', cottage, 'harbour'), ('Cedar cottage', cottage, 'cedar'),
        ('Thatched farmhouse', cottage, 'farmhouse'), ('Plaster cottage', cottage, 'plaster'),
        ('Snowbound cottage', cottage, 'winter'), ('Village supermarket', storefront, 'shop'),
        ('Izakaya', storefront, 'izakaya'), ('Bathhouse', storefront, 'bath'),
        ('Workshop', storefront, 'workshop'), ('Plaster storehouse', storefront, 'storehouse'),
        ('Chapel', chapel),
    )),
    ('shrine', 'Shrine and graveyard', (
        ('Vermilion torii', torii, RED, 80), ('Stone torii', torii, STONE, 70, 'straight'),
        ('Timber torii', torii, WOOD, 64, 'straight'), ('Worship hall', shrine),
        ('Roadside shrine', shrine, True), ('Stone lantern', lantern_post, 'stone'),
        ('Paper lantern post', lantern_post, 'paper', RED), ('Temizuya pavilion', fountain, 'temizuya'),
        ('Stone water basin', fountain, 'basin'), ('Ema rack', tablet_rack, 'ema'),
        ('Omikuji rack', tablet_rack, 'omikuji'), ('Offering box', offering_box),
        ('Fox statue, left', statue, 'fox left'), ('Fox statue, right', statue, 'fox right'),
        ('Jizo statue', statue, 'jizo'), ('Grave marker', statue, 'grave'), ('Stone stair', stairs, 'steps'),
    )),
    ('waterfront', 'Fishing harbour and beach', (
        ('Fishing boat', boat, 'fishing'), ('Rowboat', boat, 'rowboat'), ('Jetty landing', dock),
        ('Fishing net', net), ('Fish crate', crate, 0, 0, 'fish'), ('Empty crate', crate),
        ('Float buoys', beach_find, 'buoys'), ('Shell scatter', beach_find, 'tideline'),
        ('Driftwood', beach_find, 'driftwood'), ('Red beach parasol', umbrella, RED),
        ('Blue beach parasol', umbrella, BLUE), ('Beach grass', ground_plant, 'grass', REED),
    )),
    ('wilds', 'Woodland, hillside and stream', (
        ('Coastal pine', grove.tree, 'pine', grove.PINE, 81, 88), ('Valley pine', grove.tree, 'pine', grove.PINE, 68, 110),
        ('Cherry blossom', grove.tree, 'broad', grove.PINK, 82, 86), ('Autumn maple', grove.tree, 'broad', grove.RED, 79, 87),
        ('Summer oak', grove.tree, 'broad', grove.GREEN, 87, 89), ('Snow pine', grove.tree, 'pine', grove.ICE, 74, 95),
        ('Bamboo grove', bamboo), ('Snow bamboo', bamboo, True), ('Mossy boulder', rocks, 'moss'),
        ('Hillside outcrop', rocks, 'cliff'), ('Snow rocks', rocks, 'snow'), ('Stepping stones', rocks, 'stepping'),
        ('Mossy log', fallen_log, 'log'), ('Cut stump', fallen_log, 'stump'),
        ('Woodland mushrooms', ground_plant, 'mushrooms', RED), ('Leaf litter scatter', ground_plant, 'leaves', MAPLE),
        ('Purple hydrangea', ground_plant, 'bush', PURPLE), ('Blue hydrangea', ground_plant, 'bush', BLUE),
        ('River reeds', ground_plant, 'grass', MOSS), ('Meadow flowers', ground_plant, 'flowers', GOLD),
        ('Red wildflowers', ground_plant, 'flowers', RED),
    )),
    ('farm', 'Rice terraces and kitchen gardens', (
        ('Rice seedlings', rice, 'seedlings'), ('Green rice', rice, 'green'), ('Ripe rice', rice, 'ripe'),
        ('Cabbage patch', crop, 'cabbage'), ('Daikon patch', crop, 'daikon'), ('Pumpkin patch', crop, 'pumpkin'),
        ('Tomato patch', crop, 'tomato'), ('Scarecrow', farm_prop, 'scarecrow'), ('Harvest bales', farm_prop, 'hay'),
        ('Waterwheel', farm_prop, 'waterwheel'), ('Water tub', farm_prop, 'tub'), ('Roofed well', fountain, 'well'),
        ('Bamboo fence', fence, 'bamboo'), ('Timber fence', fence, 'wood'), ('Low stone wall', fence, 'stone'),
        ('Stream crossing', stairs, 'bridge'),
    )),
    ('street', 'Market, street and festival', (
        ('Produce stall', stall, 'greens', TEAL), ('Fish stall', stall, 'fish', BLUE),
        ('Fruit stall', stall, 'fruit', RED), ('Tea stall', stall, 'tea', GOLD),
        ('Fruit crate', crate, 0, 0, 'fruit'), ('Produce crate', crate, 0, 0, 'greens'),
        ('Wooden bench', bench, 'back'), ('Stone bench', bench, 'stone'),
        ('Trail signpost', sign, 'trail'), ('Sandwich board', sign, 'sandwich'),
        ('Vending machine', vending), ('Post box', postbox), ('Festival banner', festive, 'banner'),
        ('Lantern string', festive, 'lanterns'), ('Picnic blanket', picnic),
    )),
    ('interior', 'Interiors and furnishings', (
        ('Indigo futon', textile, 'futon', BLUE), ('Rust futon', textile, 'futon', RED),
        ('Woven rug', textile, 'rug', TEAL), ('Red cushion', textile, 'cushion', RED),
        ('Indigo cushion', textile, 'cushion', BLUE), ('Round low table', table, 'round'),
        ('Square low table', table, 'square'), ('Low stool', table, 'stool'),
        ('Pantry shelves', shelving, 'pantry'), ('Shop shelves', shelving, 'grocery'),
        ('Empty bookcase', shelving, 'empty'), ('Kitchen sink', kitchen_fit, 'sink'),
        ('Two-ring stove', kitchen_fit, 'stove'), ('Kitchen counter', kitchen_fit, 'counter'),
        ('Tea set', kettle, 'tea'), ('Sake set', kettle, 'sake'), ('Cup cluster', kettle, 'cups'),
        ('Bonsai', potted, 'bonsai', TEAL), ('Terracotta planter', potted, 'flower', RED),
        ('Blue planter', potted, 'leaf', BLUE), ('Floor lamp', lamp, 'floor'),
        ('Andon lamp', lamp, 'andon'), ('Shoji folding screen', screen),
    )),
    ('grove', 'Flowering trees and understory', grove.GROVE),
)


def sprite(entry, idx):
    _, draw, *args = entry
    p = Pixels(SIZE, PIVOT, seed=idx*41+603)
    draw(p, *args)
    return p.image if draw.__module__ == grove.__name__ else finish(p)


def tile_coordinates(index):
    return index % COLUMNS, index // COLUMNS


def art_palette():
    header = ['[gd_resource type="TileSet" format=3]', '']
    sources = []
    images = {}
    for group_id, (key, title, entries) in enumerate(GROUPS):
        rows = ceil(len(entries)/COLUMNS)
        atlas = Image.new('RGBA', (COLUMNS*SIZE[0], rows*SIZE[1]))
        icons = Image.new('RGBA', (COLUMNS*32, rows*32))
        header.extend((
            f'[ext_resource type="Texture2D" path="{RES}/{key}_brushes.png" id="{key}_brushes"]',
            f'[ext_resource type="Texture2D" path="{RES}/{key}.png" id="{key}_art"]',
        ))
        sources += ['', f'[sub_resource type="TileSetAtlasSource" id="{key}"]',
                    f'resource_name = "{title}"', f'texture = ExtResource("{key}_brushes")',
                    'texture_region_size = Vector2i(32, 32)', f'metadata/artwork = ExtResource("{key}_art")']
        for idx, entry in enumerate(entries):
            name = entry[0]
            img = sprite(entry, idx+group_id*100)
            x, y = tile_coordinates(idx)
            atlas.alpha_composite(img, (x*SIZE[0], y*SIZE[1]))
            if img.getbbox() is None:
                raise ValueError(f'Empty sprite {name}')
            icon = img.crop(img.getbbox())
            icon.thumbnail((30, 30), Image.Resampling.NEAREST)
            icons.alpha_composite(icon, (x*32+(32-icon.width)//2, y*32+31-icon.height))
            sources += [f'{x}:{y}/0 = 0', f'{x}:{y}/0/custom_data_0 = "{name}"']
            images[name] = img
        atlas.save(ASSETS / f'{key}.png')
        icons.save(ASSETS / f'{key}_brushes.png')

    footer = ['', '[resource]', 'tile_size = Vector2i(32, 32)',
              'custom_data_layer_0/name = "Name"', 'custom_data_layer_0/type = 4']
    footer += [f'sources/{i} = SubResource("{key}")' for i, (key, _, _) in enumerate(GROUPS)]
    (WORLD / 'locale_scenery.tres').write_text('\n'.join(header+sources+footer)+'\n', encoding='utf-8')
    for entry in GROUPS[0][2][:5]:
        # Door anchor (96,160) in the atlas becomes (80,144) in the live sprite.
        skin = images[entry[0]].crop((16, 16, 192, 176))
        skin.save(ASSETS / f'cottage_{entry[2]}.png')
    return images


def floor_palette():
    img = Image.new('RGBA', (64, len(SURFACES)*16))
    lines = ['[gd_resource type="TileSet" format=3]', '',
             f'[ext_resource type="Texture2D" path="{RES}/surfaces.png" id="surfaces"]', '',
             '[sub_resource type="TileSetAtlasSource" id="surfaces"]', 'resource_name = "Locale surfaces"',
             'texture = ExtResource("surfaces")', 'texture_region_size = Vector2i(16, 16)']
    for y, (name, pattern, ramp) in enumerate(SURFACES):
        for x in range(4):
            if name in MATERIALS:
                tile = field(name, 16, 335+x)
            else:
                tile = surface(pattern, ramp, x)
            img.alpha_composite(tile, (x*16, y*16))
            lines += [f'{x}:{y}/0 = 0', f'{x}:{y}/0/custom_data_0 = "{name}"']
    lines += ['', '[resource]', 'tile_size = Vector2i(16, 16)', 'custom_data_layer_0/name = "Name"',
              'custom_data_layer_0/type = 4', 'sources/0 = SubResource("surfaces")']
    img.save(ASSETS / 'surfaces.png')
    (WORLD / 'locale_surfaces.tres').write_text('\n'.join(lines)+'\n', encoding='utf-8')
    return img


def catalog(images, floors):
    cols, cell_w, cell_h = 7, 158, 104
    height = 66 + sum(31+ceil(len(entries)/cols)*cell_h for _, _, entries in GROUPS) + 40+48*ceil(len(SURFACES)/8)
    page = Image.new('RGB', (cols*cell_w+24, height), '#222a2e')
    draw = ImageDraw.Draw(page)
    title, heading, label = (ImageFont.load_default(size=n) for n in (31, 20, 12))
    draw.text((20, 15), 'Engawa locale tilesets', fill='#f7e8ca', font=title)
    y = 62
    for _, name, entries in GROUPS:
        draw.text((20, y), name, fill='#c9dda6', font=heading)
        y += 31
        for i, (name, *_) in enumerate(entries):
            x, top = 12+i%cols*cell_w, y+i//cols*cell_h
            draw.rounded_rectangle((x+2, top+2, x+cell_w-4, top+cell_h-5), radius=5, fill='#3b4746')
            art = images[name].crop(images[name].getbbox())
            if max(art.size) < 46:
                art = art.resize((art.width*2, art.height*2), Image.Resampling.NEAREST)
            art.thumbnail((cell_w-16, cell_h-24), Image.Resampling.NEAREST)
            page.paste(art, (x+(cell_w-art.width)//2, top+81-art.height), art)
            draw.text((x+cell_w//2, top+92), name, fill='#f2e4cb', font=label, anchor='mm')
        y += ceil(len(entries)/cols)*cell_h
    draw.text((20, y+6), 'Surfaces · four variants per material', fill='#c9dda6', font=heading)
    for i, (name, *_) in enumerate(SURFACES):
        x, top = 19+i%8*138, y+40+i//8*48
        band = floors.crop((0, i*16, 64, i*16+16))
        page.paste(band, (x, top))
        draw.text((x, top+20), name, fill='#f2e4cb', font=label)
    page.save(ROOT/'docs/images/locale-tilesets.png', optimize=True)


def main():
    ASSETS.mkdir(parents=True, exist_ok=True)
    WORLD.mkdir(parents=True, exist_ok=True)
    images, floors = art_palette(), floor_palette()
    catalog(images, floors)
    build_showcase(GROUPS, SURFACES, images, floors, WORLD, ROOT/'docs/images/locale-showcase.png')


if __name__ == '__main__':
    main()
