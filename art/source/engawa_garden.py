"""Eight original dusk-garden props for the Engawa coastal locale."""

from pathlib import Path

from PIL import Image

from joinery import finish
from locale_pixels import GOLD, MAPLE, MOSS, PLASTER, PURPLE, REED, SAKURA, STONE, TEAL, WOOD, Pixels


SEA_STONE = ('#354b52', '#536b70', '#759092', '#a4b5a8', '#d4d3bd')
BLUE_HYDRANGEA = ('#424b6c', '#5e6e91', '#8294b0', '#b0b9c8', '#e0d7d0')
TERRACOTTA = ('#613b3b', '#884847', '#ad5e50', '#d18362', '#edaf7c')


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / 'src/Game/assets/original/locales/engawa_garden.png'
SIZE = (192, 176)
PIVOT = (96, 160)
HEIGHTS = (26, 13, 36, 19, 18, 29, 22, 16)


def lantern(p):
    p.shadow(-20, -3, 42, 8)
    # Broad mossed plinth, stout shaft, and unmistakable stone firebox.
    p.poly([(-16, -4), (-13, -9), (13, -9), (17, -4), (14, 0), (-14, 0)], STONE[0])
    p.poly([(-14, -5), (-11, -8), (11, -8), (14, -5), (12, -2), (-12, -2)], STONE[2])
    p.line([(-12, -7), (10, -7)], STONE[4])
    p.poly([(-7, -9), (-5, -14), (-4, -36), (4, -36), (5, -14), (8, -9)], STONE[0])
    p.box(-4, -32, 7, 19, STONE[2])
    p.box(-3, -31, 2, 16, STONE[3])
    p.box(2, -30, 1, 14, STONE[1])
    p.box(-5, -28, 10, 2, STONE[0])
    p.box(-5, -20, 10, 2, STONE[0])
    p.box(-2, -26, 5, 6, '#a96843')
    p.box(-1, -25, 3, 4, GOLD[3])
    p.box(0, -24, 1, 2, GOLD[4])
    p.poly([(-12, -37), (-8, -42), (8, -42), (13, -37), (9, -34), (-9, -34)], STONE[0])
    p.poly([(-9, -38), (-6, -40), (7, -40), (10, -37), (7, -36), (-8, -36)], STONE[3])
    p.box(-6, -43, 12, 2, STONE[0])
    p.box(-4, -44, 8, 1, STONE[4])
    for x, y in [(-12, -10), (10, -11), (-8, -35), (8, -36), (-4, -6)]:
        p.foliage(x, y, 4, 2, MOSS)


def basin(p):
    p.shadow(-24, -3, 51, 8)
    p.poly([(-23, -16), (-17, -22), (17, -22), (23, -16), (20, -5), (14, 0), (-15, 0), (-21, -5)], STONE[0])
    p.poly([(-20, -15), (-16, -19), (16, -19), (20, -15), (17, -7), (13, -3), (-14, -3), (-18, -7)], STONE[2])
    p.oval(-17, -21, 34, 9, STONE[0])
    p.oval(-14, -20, 28, 6, STONE[4])
    p.oval(-12, -19, 24, 4, '#355d62')
    p.line([(-8, -18), (-3, -19), (4, -18)], '#a9c9b1')
    p.box(7, -18, 4, 1, TEAL[4])
    p.line([(-19, -8), (-13, -5), (13, -5), (18, -9)], STONE[3])
    p.box(-13, -3, 4, 1, STONE[4])
    for x, y in [(-19, -2), (-15, -3), (16, -2)]:
        p.foliage(x, y, 4, 2, MOSS)


def maple(p):
    p.shadow(-22, -3, 47, 8)
    p.urn(0, 0, 29, 23, TERRACOTTA)
    p.poly([(-14, -18), (-11, -23), (11, -23), (14, -18), (11, -15), (-11, -15)], '#713b3c')
    p.box(-11, -19, 22, 2, '#d48556')
    p.line([(0, -21), (1, -37), (-4, -47)], WOOD[1], 4)
    p.line([(0, -35), (8, -43), (12, -53)], WOOD[1], 3)
    p.line([(-3, -42), (-11, -46), (-14, -53)], WOOD[2], 2)
    p.line([(6, -43), (2, -51)], WOOD[2], 2)
    for x, y, rx, ry in [(-14, -54, 10, 6), (-4, -59, 11, 7), (9, -56, 12, 7),
                          (16, -49, 8, 6), (-8, -47, 9, 5)]:
        p.foliage(x, y, rx, ry, MAPLE)
    for x, y in [(-19, -50), (-7, -62), (10, -59), (18, -47)]:
        p.line([(x, y), (x+3, y+3)], MAPLE[4], 2)
    p.box(-8, -10, 2, 6, '#d48556')
    p.line([(2, -13), (10, -12)], '#e6a06a')


def hydrangea(p):
    p.shadow(-25, -3, 53, 8)
    p.poly([(-22, -17), (-18, -21), (18, -21), (22, -17), (18, -3), (13, 0), (-15, 0), (-20, -4)], '#624354')
    p.poly([(-19, -16), (-16, -19), (16, -19), (19, -16), (16, -5), (12, -2), (-14, -2), (-17, -5)], '#a55f59')
    p.box(-17, -16, 34, 2, '#e2a278')
    p.box(-13, -12, 26, 1, '#74434d')
    for x, y in [(-13, -20), (10, -18)]:
        p.line([(x, y), (x+(-2 if x < 0 else 2), y-17)], MOSS[2], 2)
        p.line([(x+2, y-5), (x+8, y-8)], MOSS[3], 2)
    for x, y in [(-13, -34), (-5, -37), (5, -34), (13, -31), (-10, -26), (1, -28), (9, -25)]:
        p.foliage(x, y, 6, 4, MOSS)
    for x, y, ramp in [(-14, -39, PURPLE), (-5, -42, PURPLE), (5, -39, BLUE_HYDRANGEA),
                       (13, -35, PURPLE), (-10, -31, BLUE_HYDRANGEA), (1, -34, PURPLE), (9, -30, BLUE_HYDRANGEA)]:
        p.foliage(x, y, 5, 4, ramp)
        p.box(x-1, y-1, 2, 2, '#f0c6b9')
    p.line([(-4, -22), (5, -22)], '#d38b76')


def cosmos(p):
    p.shadow(-25, -3, 52, 8)
    p.poly([(-23, -18), (-18, -23), (18, -23), (23, -18), (19, -3), (14, 0), (-17, 0), (-21, -4)], '#48383b')
    p.poly([(-20, -17), (-16, -20), (16, -20), (20, -17), (17, -5), (13, -2), (-15, -2), (-18, -5)], WOOD[1])
    p.box(-17, -17, 34, 2, WOOD[4])
    p.box(-13, -13, 26, 1, WOOD[0])
    for x, y, lean in [(-13, -20, -5), (-7, -20, 2), (0, -20, -2), (7, -20, 3), (13, -20, 6)]:
        p.line([(x, y), (x+lean, y-21)], MOSS[2], 2)
        p.line([(x, y-9), (x-5, y-13)], MOSS[3], 2)
        p.line([(x+lean, y-11), (x+lean+4, y-14)], MOSS[3], 2)
        p.oval(x+lean-3, y-24, 6, 6, SAKURA[2])
        p.oval(x+lean-2, y-23, 4, 4, SAKURA[4])
        p.box(x+lean, y-22, 2, 2, GOLD[4])
    p.box(-8, -9, 5, 1, WOOD[3])
    p.box(5, -12, 6, 1, WOOD[2])


def screen(p):
    p.shadow(-27, -3, 56, 8)
    p.plank(-25, -49, 5, 49, WOOD)
    p.plank(20, -49, 5, 49, WOOD)
    p.plank(-26, -49, 53, 5, WOOD)
    p.plank(-26, -7, 53, 5, WOOD)
    p.box(-20, -43, 40, 34, '#314344')
    p.box(-18, -41, 36, 30, '#526a58')
    for x in range(-16, 19, 5):
        p.line([(x, -40), (x+2, -11)], REED[1], 2)
        p.line([(x+2, -39), (x+4, -12)], REED[3], 1)
    for y in (-35, -28, -21, -14):
        p.line([(-19, y), (19, y-2)], WOOD[1], 2)
    p.box(-24, -44, 3, 35, WOOD[4])
    p.box(21, -45, 2, 34, WOOD[3])
    p.box(-19, -46, 39, 2, WOOD[4])
    p.foliage(-21, -5, 5, 3, MOSS)


def steps(p):
    p.shadow(-34, -3, 70, 9)
    # Low, broad descending slabs: decorative paving, not a vertical staircase.
    for y, half, tone in [(-31, 19, 2), (-23, 25, 3), (-15, 31, 2), (-7, 36, 3)]:
        p.poly([(-half, y), (-half+4, y-4), (half-3, y-4), (half, y), (half-2, y+5), (-half+2, y+5)], STONE[0])
        p.poly([(-half+2, y), (-half+1, y-2), (half-4, y-2), (half-1, y), (half-3, y+3), (-half+2, y+3)], STONE[tone])
        p.line([(-half+1, y-1), (half-4, y-1)], STONE[4])
        p.line([(-half+3, y+3), (half-3, y+3)], STONE[1])
    for x, y in [(-25, -6), (25, -5), (-17, -14), (16, -22), (-10, -30)]:
        p.box(x, y, 3, 1, MOSS[2])
    p.foliage(-29, -3, 5, 2, MOSS)
    p.foliage(30, -2, 4, 2, MOSS)


def shore(p):
    p.shadow(-31, -3, 65, 8)
    p.rock(-24, 0, 30, 20)
    p.rock(0, 1, 23, 16)
    p.rock(17, 0, 17, 12)
    p.rock(-6, 0, 14, 11, SEA_STONE)
    for x, h, lean in [(-26, 24, -7), (-21, 31, -5), (-14, 27, 4), (12, 22, 5), (19, 29, 8), (25, 23, 4)]:
        p.line([(x, -2), (x+lean, -h)], REED[1], 2)
        p.line([(x, -3), (x+lean+2, -h+5)], REED[3], 1)
        p.line([(x-1, -h+7), (x-5, -h+12)], REED[2])
    p.line([(-19, -8), (-14, -9), (-10, -8)], '#a8c6b7')
    p.box(4, -7, 6, 1, STONE[4])
    p.foliage(-24, -11, 5, 3, MOSS)
    p.foliage(21, -10, 4, 2, MOSS)


DRAWINGS = (lantern, basin, maple, hydrangea, cosmos, screen, steps, shore)


def main():
    atlas = Image.new('RGBA', (SIZE[0] * len(DRAWINGS), SIZE[1]))
    for column, (draw, target_height) in enumerate(zip(DRAWINGS, HEIGHTS)):
        p = Pixels(SIZE, PIVOT, seed=194 + column * 37)
        draw(p)
        sprite = finish(p)
        bounds = sprite.getchannel('A').getbbox()
        sprite = sprite.crop(bounds)
        target_width = max(1, round(sprite.width * target_height / sprite.height))
        sprite = sprite.resize((target_width, target_height), Image.Resampling.NEAREST)
        atlas.alpha_composite(sprite, (column * SIZE[0] + PIVOT[0] - target_width // 2,
                                      PIVOT[1] - target_height))
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(OUTPUT, optimize=True)
    print(f'{OUTPUT}: {atlas.size}')


if __name__ == '__main__':
    main()
