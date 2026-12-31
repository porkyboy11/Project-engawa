"""Sixteen-pixel repeatable floor and ground materials for the locale palette."""

from PIL import Image

from locale_pixels import BLUE, GOLD, MAPLE, MOSS, PLASTER, REED, RED, SNOW, STONE, TEAL, TILE, WOOD, Pixels


def surface(pattern, ramp, variant):
    p = Pixels((16, 16), (0, 0), variant + 101)
    p.box(0, 0, 16, 16, ramp[2])
    if pattern in ('boards', 'vertical'):
        for y in range(0, 16, 4):
            p.box(0, y, 16, 1, ramp[1])
            p.box(0, y+1, 16, 1, ramp[3])
            joint = ((y//4)*7+variant*5)%16
            p.box(joint, y+1, 1, 3, ramp[1])
            for _ in range(3):
                p.box(p.rng.randrange(14), y+p.rng.choice((2, 3)), 2, 1, p.rng.choice(ramp[1:4]))
        if pattern == 'vertical':
            return p.image.transpose(Image.Transpose.ROTATE_90)
    elif pattern == 'tatami':
        for y in range(16):
            for x in range(16):
                if (x+y*2+variant)%5 == 0:
                    p.box(x, y, 1, 1, ramp[3 if y%3 else 1])
        p.box(0, 0, 1, 16, MOSS[0])
        p.box(1, 0, 1, 16, MOSS[2])
        p.box(15, 0, 1, 16, MOSS[1])
    elif pattern in ('pavers', 'brick', 'checker', 'tile'):
        side = 4 if pattern in ('checker', 'tile') else 8
        for y in range(0, 16, side):
            offset = -4 if pattern == 'brick' and y == 8 else 0
            for x in range(offset, 16, side):
                tone = 1+(x//side+y//side)%2 if pattern == 'checker' else 2
                p.box(x, y, side, side, ramp[0 if pattern == 'tile' else 1])
                p.box(x+1, y+1, side-1, side-1, ramp[tone])
                p.box(x+1, y+1, side-1, 1, ramp[min(tone+1, 4)])
                if side == 8:
                    for _ in range(4):
                        p.box(x+p.rng.randint(2, 7), y+p.rng.randint(2, 7), 1, 1, p.rng.choice(ramp[2:4]))
    elif pattern == 'cobbles':
        p.box(0, 0, 16, 16, ramp[1])
        for x, y, w, h in [(0, 1, 5, 5), (6, 1, 9, 4), (0, 7, 7, 4), (8, 6, 7, 5), (0, 12, 4, 4), (5, 12, 10, 4)]:
            p.oval(x, y, w, h, p.rng.choice(ramp[2:4]))
            p.box(x+1, y+1, max(1, w//2-1), 1, ramp[4])
    elif pattern == 'furrows':
        for y in (1, 6, 11):
            p.box(0, y, 16, 2, ramp[1])
            p.box(0, y+2, 16, 1, ramp[3])
            for _ in range(3):
                p.box(p.rng.randrange(13), y+2, 3, 1, ramp[4])
    elif pattern == 'water':
        for y in (1, 5, 9, 13):
            x = p.rng.randrange(10)
            p.box(x, y, p.rng.randint(3, 6), 1, ramp[3])
            p.box((x+8)%15, y+1, p.rng.randint(1, 4), 1, ramp[1])
    else:
        for i in range(36):
            u, v = p.rng.randrange(16), p.rng.randrange(16)
            color = p.rng.choice(ramp[1:])
            p.box(u, v, 1+(i%5 == 0), 1, color)
    return p.image


SURFACES = (
    ('Cedar boards', 'boards', WOOD), ('Blond boards', 'boards', GOLD),
    ('Dark boards', 'boards', TILE), ('Pier boards', 'vertical', PLASTER),
    ('Tatami mats', 'tatami', REED), ('Bath mosaic', 'tile', TEAL),
    ('Shop checker', 'checker', STONE), ('Terracotta tiles', 'pavers', RED),
    ('Shrine flagstones', 'pavers', STONE), ('River cobbles', 'cobbles', BLUE),
    ('Brick pavement', 'brick', MAPLE), ('Courtyard gravel', 'scatter', PLASTER),
    ('Forest duff', 'scatter', MOSS), ('Autumn litter', 'scatter', MAPLE),
    ('Mountain scree', 'scatter', STONE), ('Snow field', 'scatter', SNOW[1:]+(SNOW[4],)),
    ('Dry coastal sand', 'scatter', GOLD[1:]+(PLASTER[4],)), ('Wet coastal sand', 'scatter', PLASTER),
    ('Garden furrows', 'furrows', WOOD), ('Rice paddy water', 'water', TEAL),
    ('Stream shallows', 'water', BLUE), ('Meadow', 'scatter', REED),
    ('Tea-green tile', 'tile', MOSS), ('Pale kitchen tile', 'pavers', SNOW),
    ('Harbour water', 'water', ('#295465', '#397988', '#488c94', '#61a3a4', '#90c7bf')),
    ('Fresh grass', 'scatter', ('#4d704a', '#809b59', '#92aa64', '#9eb575', '#aabd7c')),
    ('Beach boards', 'boards', PLASTER), ('Cinder footpath', 'scatter', TILE),
    ('Moss garden', 'field', MOSS), ('Clover lawn', 'field', MOSS),
    ('Shaded verge', 'field', MOSS), ('Sunlit grass', 'field', REED),
)
