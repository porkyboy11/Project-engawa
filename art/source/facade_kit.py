"""Bake the Harbour cottage's interchangeable exterior finishes.

Run `python -B art/source/facade_kit.py` with Pillow installed. Use
`--preview <path>` to also save a labelled comparison grid.
"""

from argparse import ArgumentParser
from pathlib import Path

from PIL import Image, ImageDraw

from architecture import (CHESTNUT, COPPER, SLATE, brackets, column, gable,
                          shrub, steps, veranda, vine)
from grove import LILAC
from joinery import finish, shade_rect, tone
from locale_buildings import door, flower_box, foundation, wall
from locale_pixels import BLUE, GOLD, MOSS, PLASTER, RED, STONE, TEAL, WOOD, Pixels


ASSETS = Path(__file__).resolve().parents[2] / 'src/Game/assets/original/locales'
SIZE = (176, 160)

WHITE_PLASTER = ('#53505b', '#8c8490', '#b8b5b4', '#e5dfd2', '#fff3dd')
DARK_TIMBER = ('#272330', '#43353d', '#665050', '#96716a', '#c09a81')
CEDAR = ('#463034', '#694039', '#a16c49', '#c58a5b', '#e5b27c')

# Order matches the editor choices. Keep roof/eaves pigments separate from the
# wall and joinery, so either finish can be changed without picking the other.
ROOFS = (
    ('Harbour Slate', SLATE, CHESTNUT),
    ('Rust Clay', RED, ('#321b25', '#5a282d', '#903d32', '#c77949', '#eba971')),
    ('Verdigris Tile', COPPER, ('#212d32', '#38504a', '#54796a', '#83a58a', '#bad1a5')),
)
FRONTS = (
    ('Cream Plaster', PLASTER, TEAL, WOOD, CHESTNUT, False),
    ('Cedar Weatherboard', CEDAR, CHESTNUT, CEDAR, CHESTNUT, True),
    ('White Plaster & Dark Timber', WHITE_PLASTER, DARK_TIMBER, DARK_TIMBER, DARK_TIMBER, False),
)


def facade(roof_style, front_style):
    _, tile, eaves = ROOFS[roof_style]
    _, plaster, trim, timber, posts, weatherboard = FRONTS[front_style]
    # Preserve the locale artist's lighting, seed and 16 px crop of the atlas.
    # As in cottage_harbour, that puts the live door anchor at (80, 144).
    p = Pixels((192, 176), (96, 160), seed=603)

    # Adapt the harbour building from locale_buildings and its domestic
    # detailing from architecture. Keep the painter's order where they overlap.
    foundation(p, -71, -1, 156)
    wall(p, -70, -72, 147, 62, plaster, timber, weatherboard)
    if front_style == 2:
        # A dark boarded dado below the white plaster panels.
        for y in (-30, -24, -18):
            p.box(-66, y, 140, 6, timber[1])
            p.box(-66, y+1, 140, 1, timber[3])
            p.box(-66, y+2, 140, 3, tone(timber, 20))
    wall(p, 39, -51, 46, 41, trim, timber, True)
    p.window(-57, -48, 31, 22, lattice=True, trim=trim)
    p.window(26, -48, 17, 22, lattice=True, trim=trim)
    p.window(54, -40, 23, 21, lit=True, trim=timber)

    p.panel(-49, -135, 13, 24, STONE)
    for y in (-131, -126, -121):
        p.box(-48, y, 11, 1, STONE[1])
        p.box(-46+(y%2)*5, y+1, 1, 4, STONE[1])
    p.panel(-51, -138, 17, 5, tile)
    p.roof(-77, -116, 142, 49, tile, 20, 2)
    p.roof(42, -66, 47, 16, tile, 7)

    p.panel(-62, -21, 108, 11, timber, 6)
    door(p, -10, -46, 20, 37, trim, True)
    veranda(p, -63, -12, 138, posts)
    flower_box(p, -57, -14, 30, GOLD)
    p.urn(69, -6, 13, 13, BLUE)
    p.shoots(69, -17, 9, 9, MOSS, None, 8)

    brackets(p, -68, -64, 111, eaves)
    p.panel(-62, -56, 44, 5, timber)
    p.panel(23, -56, 23, 5, timber)
    shade_rect(p, 23, -51, 23, 7)
    shade_rect(p, -60, -51, 40, 7)
    for x in (-65, -21, 21, 47):
        column(p, x, -61 if x != 47 else -48, -10, 5, posts)
    p.panel(-44, -94, 31, 20, eaves, 5)
    p.window(-39, -91, 21, 11, True, True, eaves)
    gable(p, -29, -95, 22, 9, tile, eaves)
    p.roof(-26, -62, 53, 12, tile, 6)
    for x in (-15, 15):
        p.lantern(x, -44, GOLD, 6)
    vine(p, 53, -48, 25, 9, LILAC)
    vine(p, -66, -61, 10, 14)
    shrub(p, -60, -3, 13, LILAC)
    shrub(p, 80, -3, 7)
    steps(p, -9, 24, 3)

    width, height = SIZE
    return finish(p).crop((16, 16, 16+width, 16+height))


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument('--preview', type=Path, help='Also save a labelled roof by front grid.')
    args = parser.parse_args()

    width, height = SIZE
    cell_w, cell_h = width+14, height+22
    if args.preview:
        preview = Image.new('RGBA', (len(FRONTS)*cell_w+10, len(ROOFS)*cell_h+10), '#384844')
        labels = ImageDraw.Draw(preview)

    for roof_index, (roof_name, *_) in enumerate(ROOFS):
        for front_index, (front_name, *_) in enumerate(FRONTS):
            art = facade(roof_index, front_index)
            art.save(ASSETS / f'facade_kit_{roof_index}_{front_index}.png', optimize=True)
            if args.preview:
                x, y = 12+front_index*cell_w, 4+roof_index*cell_h
                labels.text((x, y), roof_name, fill='#ffe2a5')
                labels.text((x, y+12), front_name, fill='#e9e3d1')
                preview.alpha_composite(art, (x, y+19))

    if args.preview:
        preview.save(args.preview, optimize=True)


if __name__ == '__main__':
    main()
