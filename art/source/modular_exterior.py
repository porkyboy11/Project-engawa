"""Bake native-pixel modules for the footprint-sized Harbour exteriors.

Run `python -B art/source/modular_exterior.py` with Pillow installed. The two
atlases are assembled (without resampling) by world/modular_exterior.gd.
"""

from math import sin
from random import Random

from architecture import gable, steps
from facade_kit import ASSETS, FRONTS, ROOFS
from joinery import shade_rect, tone
from locale_buildings import door, flower_box
from locale_pixels import BLUE, GOLD, MOSS, STONE, Pixels

from PIL import Image


ROOF_BAY = 32
ROOF_WIDTH = ROOF_BAY * 3
FRONT_BAY = 16
FRONT_HEIGHT = 64
FRONT_PIVOT = 48
EXTRA_HEIGHT = 56
DEPTHS = range(6, 21)


def roof_height(depth):
    return (depth + 1) * 16 - 36


def tiled_roof(depth, style):
    """A hipped kawara roof: two fixed ends and a 32 px repeating span."""
    _, tile, eaves = ROOFS[style]
    height = roof_height(depth)
    p = Pixels((ROOF_WIDTH, height), (0, 0))
    ridge = min(30, 15 + (depth - 6) * 2)
    eave = height - 9
    lower_eave = ridge + round((eave - ridge) * .57)
    for x in range(ROOF_WIDTH):
        edge = min(x, ROOF_WIDTH - 1 - x)
        lift = round(4 * max(0, 1 - edge / 19) ** 2)
        end = eave - lift
        start = ridge + round((end - ridge) * max(0, 1 - edge / 24) ** 1.35)
        back = start if edge < 24 else ridge - min(12, (edge - 24) * 2)
        rng = Random(431 + x % 16)
        for y in range(back, end + 1):
            t = max(0, (y - ridge) / (eave - ridge))
            hip = 24 - 12 * t
            side = edge < hip
            phase = (edge + (1 - t) * 4) if side else x
            roll = int(phase) % 8
            course = (y + (roll < 3) + int(2 * t * t)) % 7
            level = 27 - 7 * t + (-8, 5, 7, 3, 0, -2, -3, -4)[roll]
            level += (-7, 1, 0, 1, -1, 4, -3)[course]
            level += ((x // 8 + y // 7) % 2 - 0.5) * 2 + rng.uniform(-2, 2)
            level += 1.9 * sin(y * .19)
            if depth >= 11 and edge >= 10:
                # A lower projecting course, with a deep lip over the lower
                # run of tiles. Taper the relief into the hipped ends.
                offset = y - lower_eave + round(4 * max(0, 1 - edge / 25) ** 2)
                if offset < 0:
                    level += 2.5
                elif offset <= 7:
                    lip = (1, 10, 6, -13, -17, -12, -8, -4)[offset]
                    level += lip * min(1, (edge - 9) / 7)
            if y < ridge:
                level -= 8
            if side:
                level += 3 if x < ROOF_BAY else -7
            if abs(edge - hip) < 1.2 and y > start + 1:
                level = 36 if edge < hip else 11
            if y == back:
                level = 6
            p.box(x, y, 1, 1, tone(tile, level))

        # Rounded tile noses, shadow lip and exposed rafters.
        roll = x % 8
        p.box(x, end, 1, 2, tone(tile, 5))
        p.box(x, end + 1, 1, 2, tone(tile, (8, 23, 37, 31, 12, 8, 10, 11)[roll]))
        p.box(x, end + 3, 1, 1, tone(tile, 5))
        if edge >= 5:
            p.box(x, end + 4, 1, 4, tone(eaves, 12 if roll > 2 else 23))
            p.box(x, end + 4, 1, 1, tone(eaves, 18 if roll > 2 else 35))
            p.box(x, end + 7, 1, 1, tone(eaves, 5))

        if 24 <= x < ROOF_WIDTH - 24:
            for dy, level in enumerate((6, 24, 37, 30, 23, 16, 5)):
                p.box(x, ridge - 5 + dy, 1, 1, tone(tile, level - (5 if roll == 0 else 0)))

    for x in (24, ROOF_WIDTH - 25):
        p.oval(x - 3, ridge - 6, 7, 8, tone(tile, 5))
        p.oval(x - 2, ridge - 5, 5, 5, tone(tile, 31))
        p.oval(x - 1, ridge - 4, 3, 3, tone(tile, 13))
    for x, side in ((2, 1), (ROOF_WIDTH - 3, -1)):
        p.line([(x + 6 * side, eave), (x, eave - 3), (x - side, eave - 8)], tile[0], 2)
        p.box(x - 1, eave - 8, 3, 2, GOLD[2])
    return p.image


def roof_details(style):
    _, tile, eaves = ROOFS[style]
    p = Pixels((ROOF_WIDTH, EXTRA_HEIGHT), (0, 0), 103)
    # A ventilated dormer, an entry awning, and a small capped flue.
    p.panel(6, 20, 28, 16, eaves, 5)
    p.window(10, 22, 20, 10, lit=True, lattice=True, trim=eaves)
    p.box(7, 35, 27, 2, eaves[0])
    gable(p, 20, 21, 17, 9, tile, eaves)
    p.roof(43, 8, 26, 7, tile, 4, 1)
    p.box(47, 17, 18, 2, eaves[0])
    p.box(47, 17, 2, 2, eaves[3])
    p.box(63, 17, 2, 2, eaves[3])
    p.panel(78, 3, 9, 24, STONE, 4)
    for y in (8, 13, 18, 23):
        p.box(79, y, 7, 1, STONE[1])
        p.box(80, y - 1, 3, 1, STONE[3])
    p.panel(76, 1, 13, 5, tile)
    return p.image


def front_bay(style, kind):
    _, plaster, trim, timber, posts, weatherboard = FRONTS[style]
    p = Pixels((FRONT_BAY, FRONT_HEIGHT), (0, FRONT_PIVOT), 757 + kind * 13)
    for y in range(-47, -7):
        for x in range(FRONT_BAY):
            light = 32 - 5 * ((y + 47) / 40) ** 4 + p.rng.uniform(-2, 2)
            if weatherboard:
                light += (-11, 4, 0, -2, -4)[y % 5]
            p.box(x, y, 1, 1, tone(plaster, light))
    shade_rect(p, 0, -43, 16, 12, .78)
    if style != 1:
        for x in range(16):
            p.box(x, -16, 1, 8, tone(timber, 17 + (x % 4 == 1) * 8))
        p.box(0, -18, 16, 1, tone(timber, 11))
        p.box(0, -17, 16, 1, tone(timber, 29))
    p.box(0, -39, 16, 2, tone(posts, 15))
    p.box(0, -37, 16, 1, tone(posts, 27))

    p.box(0, -4, 16, 4, STONE[1])
    p.box(0, 0, 16, 1, STONE[0])
    p.box(0, 1, 16, 2, '#25213143')
    p.box(0, 3, 16, 1, '#25213120')
    p.box(1, -3, 1, 3, STONE[0])
    p.box(3, -3, 9, 1, STONE[2])
    for y, level in enumerate((15, 30, 21, 34, 27, 13, 20)):
        p.box(0, y - 10, 16, 1, tone(posts, level))
    p.box(3, -5, 2, 2, tone(posts, 7))
    p.box(12, -8, 1, 2, tone(posts, 13))

    if kind == 0:
        # Alternate post bays give the exposed wall a timber-frame rhythm.
        p.plank(0, -38, 3, 28, posts)
    elif kind == 1:
        p.plank(13, -38, 3, 28, posts)
    else:
        p.window(3, -29, 10, 17, lit=kind == 3, lattice=True, trim=trim)
        p.box(2, -13, 12, 1, trim[1])
        p.box(2, -12, 12, 1, trim[3])
    return p.image


def front_details(style):
    _, _, trim, _, posts, _ = FRONTS[style]
    p = Pixels((96, FRONT_HEIGHT), (0, FRONT_PIVOT), 321)
    # The door itself is exactly one bay; its steps and hood overlap the
    # adjoining bays below the floor line and above the windows respectively.
    p.panel(0, -36, 16, 36, posts, 4)
    door(p, 3, -33, 10, 32, trim, True)
    p.box(1, -1, 14, 1, STONE[3])
    p.x = 30
    steps(p, 0, 16, 3)
    p.x = 0
    p.plank(45, -39, 4, 35, posts)
    p.box(44, -7, 6, 2, posts[2])
    p.box(44, -5, 6, 2, posts[0])
    flower_box(p, 57, -3, 14, GOLD)
    p.urn(86, -2, 9, 10, BLUE)
    p.shoots(86, -12, 7, 8, MOSS, None, 8)
    return p.image


def main():
    roof_rows = sum(map(roof_height, DEPTHS))
    roofs = Image.new('RGBA', (ROOF_WIDTH * len(ROOFS), roof_rows + EXTRA_HEIGHT))
    for style in range(len(ROOFS)):
        y = 0
        for depth in DEPTHS:
            roofs.paste(tiled_roof(depth, style), (style * ROOF_WIDTH, y))
            y += roof_height(depth)
        roofs.paste(roof_details(style), (style * ROOF_WIDTH, y))
    roofs.save(ASSETS / 'modular_exterior_roofs.png', optimize=True)

    fronts = Image.new('RGBA', (64 + 96, FRONT_HEIGHT * len(FRONTS)))
    for style in range(len(FRONTS)):
        y = style * FRONT_HEIGHT
        for kind in range(4):
            fronts.paste(front_bay(style, kind), (kind * FRONT_BAY, y))
        fronts.paste(front_details(style), (64, y))
    fronts.save(ASSETS / 'modular_exterior_fronts.png', optimize=True)


if __name__ == '__main__':
    main()
