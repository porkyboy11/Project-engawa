"""Recolour our original Aki pixel body for two first-slice neighbours.

Run from the repository root: python art/source/household_newcomers.py
The 16x24 figures are deliberately simple stand-ins until character layers
and bespoke silhouettes are part of the art pipeline. No third-party assets.
"""

from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SPRITES = ROOT / "src/Game/assets/original/seaside"

BASE = Image.open(SPRITES / "aki.png").convert("RGBA")
PALETTE = {
    # Original hair, outlines, skin, clothes, trousers and warm accents.
    "hana": {
        (56, 55, 69): (58, 51, 65),
        (56, 53, 69): (48, 42, 58),
        (109, 88, 105): (117, 77, 92),
        (49, 146, 141): (139, 115, 70),
        (32, 82, 100): (74, 88, 71),
        (53, 65, 89): (66, 71, 95),
        (96, 62, 56): (91, 51, 53),
        (255, 218, 160): (246, 194, 143),
        (221, 139, 98): (206, 121, 93),
        (245, 197, 104): (235, 161, 91),
    },
    "sachi": {
        (56, 55, 69): (164, 169, 170),
        (56, 53, 69): (118, 131, 143),
        (109, 88, 105): (213, 209, 190),
        (49, 146, 141): (125, 83, 113),
        (32, 82, 100): (73, 61, 91),
        (53, 65, 89): (73, 77, 100),
        (96, 62, 56): (82, 70, 75),
        (255, 218, 160): (246, 204, 166),
        (221, 139, 98): (195, 132, 112),
        (245, 197, 104): (221, 167, 108),
    },
}

for name, colours in PALETTE.items():
    image = BASE.copy()
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            rgba = pixels[x, y]
            if rgba[3] and rgba[:3] in colours:
                pixels[x, y] = (*colours[rgba[:3]], rgba[3])
    image.save(SPRITES / f"{name}.png", optimize=True)
    print(f"Wrote {name}.png")
