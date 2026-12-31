"""Build 32 px Godot paint swatches from the two native-resolution atlases."""
from pathlib import Path
from PIL import Image

assets = Path(__file__).resolve().parents[2] / 'src/Game/assets/original/seaside'
tiles = Image.open(assets / 'terrain.png').convert('RGBA')
plants = Image.open(assets / 'garden.png').convert('RGBA')
ground = tiles.crop((0, 0, 96, 16))
ground.alpha_composite(tiles.crop((16, 128, 32, 144)), (64, 0))
ground.resize((192, 32), Image.Resampling.NEAREST).save(assets / 'ground_brushes.png')
garden = Image.new('RGBA', (128, 32))
for i, row in enumerate([0, 3, 1, 2]):
    sprite = plants.crop((0, row * 80, 64, row * 80 + 80))
    sprite = sprite.crop(sprite.getbbox())
    scale = 32 / max(sprite.size)
    icon = sprite.resize(tuple(round(x * scale) for x in sprite.size), Image.Resampling.NEAREST)
    garden.alpha_composite(icon, (32 * i + (32 - icon.width) // 2, 32 - icon.height))
garden.save(assets / 'garden_brushes.png')
