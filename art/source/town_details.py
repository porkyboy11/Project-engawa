"""Build the standalone Town Details palette from its original scenery atlases.

Run with `python -B art/source/town_details.py`; add `--street` once the optional
engawa_street.png atlas has been approved and generated.
"""

import argparse
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'src/Game/assets/original/locales'
WORLD = ROOT / 'src/Game/world/art'
REGION = (192, 176)
SWATCH = 32

GARDEN = (
    'Mossy stone lantern', 'Stone water basin', 'Potted maple',
    'Flowering hydrangea planter', 'Timber cosmos planter', 'Bamboo screen',
    'Weathered stone steps', 'Seaside grasses and rocks',
)
STREET = (
    'Red postbox', 'Navy vending machine', 'Timber bench', 'Lamp post',
    'Bus stop sign', 'Timetable shelter', 'Parked bicycle', 'Noticeboard',
)


def make_brushes(key: str) -> None:
    source_path = ASSETS / f'engawa_{key}.png'
    if not source_path.is_file():
        raise FileNotFoundError(f'Expected original atlas: {source_path}')
    atlas = Image.open(source_path).convert('RGBA')
    expected = (REGION[0] * 8, REGION[1])
    if atlas.size != expected:
        raise ValueError(f'{source_path.name} must be {expected}, got {atlas.size}')

    brushes = Image.new('RGBA', (SWATCH * 8, SWATCH))
    for column in range(8):
        cell = atlas.crop((column * REGION[0], 0, (column + 1) * REGION[0], REGION[1]))
        bounds = cell.getchannel('A').getbbox()
        if bounds is None:
            raise ValueError(f'{source_path.name} has an empty sprite in column {column}')
        icon = cell.crop(bounds)
        if max(icon.size) < 30:
            icon = icon.resize((icon.width * 2, icon.height * 2), Image.Resampling.NEAREST)
        icon.thumbnail((30, 30), Image.Resampling.NEAREST)
        brushes.alpha_composite(icon, (column * SWATCH + (SWATCH - icon.width) // 2,
                                       SWATCH - 1 - icon.height))
    brushes.save(ASSETS / f'engawa_{key}_brushes.png', optimize=True)


def resource_text(keys: tuple[str, ...]) -> str:
    lines = [
        '[gd_resource type="TileSet" format=3]',
        '',
    ]
    for key in keys:
        lines += [
            f'[ext_resource type="Texture2D" path="res://assets/original/locales/engawa_{key}.png" id="{key}_art"]',
            f'[ext_resource type="Texture2D" path="res://assets/original/locales/engawa_{key}_brushes.png" id="{key}_brushes"]',
        ]

    lines.append('')
    for key in keys:
        entries = GARDEN if key == 'garden' else STREET
        lines += [
            f'[sub_resource type="TileSetAtlasSource" id="{key}"]',
            f'resource_name = "Town Details · {key.title()}"',
            f'texture = ExtResource("{key}_brushes")',
            'texture_region_size = Vector2i(32, 32)',
        ]
        for column, label in enumerate(entries):
            lines += [
                f'{column}:0/0 = 0',
                f'{column}:0/0/custom_data_0 = "{label}"',
            ]
        lines += [f'metadata/artwork = ExtResource("{key}_art")', '']

    lines += [
        '[resource]',
        'tile_size = Vector2i(32, 32)',
        'custom_data_layer_0/name = "Name"',
        'custom_data_layer_0/type = 4',
    ]
    for source_id, key in enumerate(keys):
        lines.append(f'sources/{source_id} = SubResource("{key}")')
    return '\n'.join(lines) + '\n'


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--street', action='store_true',
                        help='also include engawa_street.png (garden remains included)')
    args = parser.parse_args()

    keys = ('garden', 'street') if args.street else ('garden',)
    for key in keys:
        make_brushes(key)
    (WORLD / 'town_details.tres').write_text(resource_text(keys), encoding='utf-8')
    print(f'Built Town Details palette for: {", ".join(keys)}')


if __name__ == '__main__':
    main()
