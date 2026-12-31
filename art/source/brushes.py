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
locales = assets.parent / 'locales'
wilds = Image.open(locales / 'wilds.png')
grove = Image.open(locales / 'grove.png')
for i, sprite in enumerate([
    wilds.crop((0, 0, 192, 176)),
    plants.crop((0, 240, 64, 320)),
    grove.crop((768, 352, 960, 528)),
    grove.crop((576, 528, 768, 704)),
]):
    sprite = sprite.crop(sprite.getbbox())
    scale = 32 / max(sprite.size)
    icon = sprite.resize(tuple(round(x * scale) for x in sprite.size), Image.Resampling.NEAREST)
    garden.alpha_composite(icon, (32 * i + (32 - icon.width) // 2, 32 - icon.height))
garden.save(assets / 'garden_brushes.png')
