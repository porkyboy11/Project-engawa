"""Outdoor landmarks, harvests, furnishings and small set dressing."""

from PIL import Image

from architecture import COPPER, CHESTNUT, brackets, column, rope, vine
from grove import GREEN, colors, plume
from joinery import shade_rect, tone

from locale_buildings import flower_box, foundation, noren
from locale_pixels import (BLUE, GOLD, INK, MAPLE, MOSS, PLASTER, PURPLE, RED,
                           REED, SAKURA, SNOW, STONE, TEAL, TILE, WOOD)


def lantern_post(p, style, ramp=STONE):
    p.shadow(-14, -4, 32, 8)
    if style == 'paper':
        p.plank(-3, -52, 6, 53)
        p.plank(-3, -49, 19, 4)
        p.lantern(13, -45, ramp, 13)
    else:
        stone_block(p, -10, -4, 21, 5)
        stone_block(p, -7, -8, 15, 4)
        stone_block(p, -4, -26, 9, 18)
        stone_block(p, -8, -28, 17, 4)
        stone_block(p, -10, -31, 21, 3)
        stone_block(p, -7, -42, 15, 11)
        p.box(-5, -41, 11, 9, '#59383a')
        p.box(-4, -40, 9, 7, '#eb8436')
        p.oval(-4, -40, 8, 7, '#ffbd48')
        p.oval(-2, -39, 4, 5, '#fff6b0')
        for x in (-3, 2):
            p.box(x, -41, 1, 9, '#79432f')
        p.box(-5, -38, 10, 1, '#a45729')
        for i in range(9):
            w = 4 + (i*i)//7
            p.box(-w, -51+i, 2*w+1, 2, GRANITE[1])
            p.box(-w+1, -51+i, w, 1, GRANITE[4])
            p.box(0, -51+i, w//2, 1, GRANITE[3])
        stone_block(p, -14, -43, 29, 3)
        for i in range(33):
            x = p.rng.randint(-12, 10)
            y = -44-p.rng.randint(0, 2)
            p.box(x, y, 2, 1, GREEN[p.rng.randint(1, 6)])
        p.oval(-3, -57, 7, 7, GRANITE[1])
        p.oval(-2, -56, 4, 4, GRANITE[4])
        p.box(-1, -58, 2, 3, GRANITE[3])
        p.shoots(-8, 1, 6, 8, MOSS, count=6)


GRANITE = colors('2c2b37 41404a 555660 717270 949280 b8af93 d6cbaa')


def stone_block(p, x, y, w, h):
    p.box(x, y, w, h, GRANITE[0])
    p.box(x+1, y+1, w-2, h-2, GRANITE[2])
    p.box(x+1, y+1, w//2, h-2, GRANITE[3])
    p.box(x+1, y, w-3, 1, GRANITE[4])
    p.box(x+1, y, w//3, 1, GRANITE[5])
    for _ in range(w*h//4):
        u, v = p.rng.randrange(1, w-1), p.rng.randrange(1, h-1)
        tone = p.rng.choice((1, 2, 3)) + int(u < w//2)
        p.box(x+u, y+v, 1, 1, GRANITE[tone])


def flagstone(p, x, y, w, h):
    p.oval(x-w//2-1, y-h//2, w+3, h+3, '#1e212d77')
    for j in range(h):
        cut = abs(j-h//2)**2//4
        start = x-w//2+cut+p.rng.randrange(2)
        end = x+w//2-cut-p.rng.randrange(2)
        for u in range(start, end+1):
            tone = 3 + p.rng.choice((0, 0, 0, -1, 1))
            if j <= 1 or u == start:
                tone += 1
            if j == h-1 or u == end:
                tone -= 2
            p.box(u, y-h//2+j, 1, 1, GRANITE[max(0, tone)])
    for _ in range(5):
        p.box(x-w//2+p.rng.randint(0, 3), y+p.rng.randint(0, 3), 1, 1, GREEN[p.rng.randint(2, 5)])


def fountain(p, kind):
    roofed = kind == 'temizuya'
    w = 53 if roofed else 31
    p.shadow(-w//2-5, -5, w+12, 10)
    if roofed:
        for u in (-29, 24):
            column(p, u+2, -45, 0, 6, CHESTNUT, True)
    p.block(-w//2, -15, w, 15, 6, STONE)
    p.oval(-w//2+5, -20, w-8, 9, STONE[0])
    p.oval(-w//2+7, -19, w-12, 7, TEAL[2])
    for i in range(12):
        p.box(p.rng.randint(-w//2+9, w//2-7), p.rng.randint(-18, -15), 3, 1, TEAL[p.rng.randint(2, 4)])
    stone_block(p, -w//2, -13, w, 5)
    stone_block(p, -w//2+2, -8, w-4, 6)
    for u in (-w//2+3, w//2-3):
        plume(p, u, -3, 6, 3, GREEN, -1)
    if kind == 'well':
        p.plank(-15, -48, 4, 38)
        p.plank(13, -48, 4, 34)
        p.plank(-18, -46, 38, 5)
        p.line([(1, -44), (1, -26)], GOLD[3])
        p.panel(-4, -27, 11, 8, WOOD, 3)
        p.roof(-23, -60, 46, 13, WOOD, 6)
    else:
        p.line([(-17, -24), (-13, -26), (10, -21)], REED[3], 4)
        p.line([(-17, -26), (-13, -28), (10, -23)], REED[4])
        for u in (-10, -3, 5):
            p.box(u, -26+(u+10)//5, 1, 4, REED[1])
        p.line([(10, -20), (10, -16)], TEAL[4])
        p.box(8, -16, 5, 1, SNOW[4])
        p.line([(-8, -20), (-5, -17)], PLASTER[4])
        if roofed:
            brackets(p, -32, -42, 64, CHESTNUT, True)
            p.roof(-38, -69, 76, 25, COPPER, 10, 2)
            rope(p, 22, -39)
            vine(p, -30, -41, 10, 10)


def tablet_rack(p, kind):
    for x in (-25, 22):
        p.plank(x, -37, 5, 37)
    p.plank(-25, -32, 52, 3)
    p.plank(-25, -18, 52, 3)
    p.roof(-30, -47, 61, 12, TEAL, 7)
    for u in range(-20, 23, 9):
        for y in (-26, -13):
            v = y+p.rng.randint(-2, 1)
            p.line([(u+2, v-6), (u+2, v)], GOLD[3])
            if kind == 'ema':
                p.poly([(u-2, v-2), (u+2, v-5), (u+6, v-2), (u+6, v+4), (u-2, v+4)], WOOD[0])
                p.box(u-1, v-2, 7, 6, GOLD[3])
                p.line([(u, v+2), (u+3, v), (u+4, v+2)], RED[1])
            else:
                p.poly([(u-1, v-3), (u+4, v-3), (u+2, v), (u+5, v+3), (u+2, v+5), (u, v+2)], PLASTER[4])


def statue(p, kind, ramp=STONE):
    p.shadow(-13, -4, 29, 8)
    stone_block(p, -13, -5, 27, 6)
    stone_block(p, -10, -9, 21, 5)
    plume(p, 8, -2, 6, 3, GREEN, -1)
    if kind.startswith('fox'):
        p.oval(-7, -24, 14, 19, ramp[1])
        p.poly([(2, -8), (10, -15), (10, -27), (7, -26), (4, -12)], ramp[2])
        p.poly([(-7, -21), (-8, -39), (-3, -35), (3, -39), (6, -31), (2, -23)], ramp[0])
        p.poly([(-6, -36), (-2, -32), (3, -36), (4, -30), (-1, -25), (-9, -27)], ramp[3])
        p.box(-8, -28, 5, 2, ramp[2])
        p.box(-4, -31, 2, 1, INK)
        p.poly([(-6, -25), (4, -25), (1, -18), (-5, -20)], RED[2])
        p.poly([(4, -10), (8, -18), (11, -26), (13, -19), (11, -12)], ramp[3])
        p.line([(10, -24), (11, -19), (9, -15)], ramp[4])
        for u in (-6, -1):
            p.box(u, -18, 3, 10, ramp[2])
            p.box(u, -17, 1, 9, ramp[4])
            p.box(u-1, -10, 4, 2, ramp[3])
        p.line([(-6, -24), (-1, -22), (3, -24)], RED[4])
        p.box(-3, -21, 3, 2, GOLD[4])
        p.box(-9, -28, 2, 2, ramp[0])
        p.line([(-6, -34), (-3, -32), (2, -34)], ramp[4])
        if kind == 'fox right':
            p.image.paste(p.image.transpose(Image.Transpose.FLIP_LEFT_RIGHT))
    elif kind == 'jizo':
        p.oval(-8, -26, 16, 22, ramp[2])
        p.oval(-7, -36, 14, 14, ramp[0])
        p.oval(-6, -35, 11, 11, ramp[3])
        p.box(-4, -29, 2, 1, ramp[1])
        p.box(2, -29, 2, 1, ramp[1])
        p.poly([(-6, -24), (5, -24), (7, -16), (-7, -16)], RED[2])
        p.box(-4, -23, 5, 1, RED[4])
        p.oval(-8, -39, 16, 9, RED[1])
        p.oval(-7, -39, 14, 7, RED[3])
        p.box(-4, -38, 5, 1, RED[4])
        for u in (-5, 1):
            p.oval(u, -21, 5, 8, ramp[1])
            p.oval(u, -21, 4, 6, ramp[3])
        p.shoots(11, -3, 9, 6, REED, SAKURA, 4)
    else:
        p.panel(-8, -32, 16, 26, ramp)
        p.box(-3, -26, 1, 12, ramp[1])
        p.box(0, -25, 1, 8, ramp[0])
        p.box(3, -25, 1, 11, ramp[1])
        p.urn(-10, -4, 9, 11, TEAL)
        p.shoots(-11, -11, 9, 7, MOSS, SAKURA, 5)


def offering_box(p):
    p.shadow(-20, -3, 45, 7)
    p.block(-20, -23, 38, 23, 7, WOOD)
    for x in range(-15, 20, 6):
        p.line([(x, -24), (x+4, -28)], WOOD[0], 2)
        p.line([(x+2, -24), (x+6, -28)], WOOD[4])
    p.panel(-17, -18, 32, 12, WOOD, 6)
    p.oval(-4, -16, 8, 8, GOLD[3])
    p.oval(-2, -14, 4, 4, WOOD[2])


def stairs(p, kind):
    w, n = (56, 5) if kind == 'steps' else (42, 3)
    for i in range(n):
        y = (i-n)*5
        p.panel(-w//2-i, y, w+2*i, 6, STONE if kind == 'steps' else WOOD, 12)
    if kind != 'steps':
        for x in (-20, 21):
            p.plank(x, -26, 4, 23)
            p.plank(x, -10, 4, 13)
            p.line([(x+1, -24), (x+1, -8)], RED[3], 2)


def boat(p, kind):
    w, h = (74, 33) if kind == 'fishing' else (53, 20)
    y = -3
    p.oval(-w//2-4, y-5, w+10, 10, '#264f6655')
    p.poly([(-w//2, y-h//2), (-w//4, y-h), (w//3, y-h+1), (w//2, y-h//2-1),
            (w//3, y), (-w//3, y)], BLUE[0])
    ramp = TEAL if kind == 'fishing' else WOOD
    p.poly([(-w//2+2, y-h//2), (-w//4, y-h+1), (w//3, y-h+2), (w//2-2, y-h//2-1),
            (w//3, y-4), (-w//3, y-4)], ramp[3])
    p.poly([(-w//2+6, y-h//2), (-w//4, y-h+4), (w//3-1, y-h+5), (w//2-7, y-h//2),
            (w//3-2, y-7), (-w//3+1, y-7)], WOOD[1])
    p.line([(-w//3, y-3), (w//3, y-3)], ramp[4], 2)
    for v in range(7, h-4, 4):
        p.line([(-w//4, y-v), (w//4, y-v)], WOOD[0])
        p.line([(-w//4, y-v-1), (w//4, y-v-1)], WOOD[2])
    for u in range(-w//3+2, w//3, 7):
        p.box(u, y-4, 2, 2, ramp[1])
        p.box(u, y-4, 1, 1, PLASTER[4])
    for x in (-w//5, w//6):
        p.line([(x+1, y-h+4), (x-3, y-7)], WOOD[3], 3)
    if kind == 'fishing':
        p.block(-10, y-32, 25, 18, 6, PLASTER, SNOW)
        p.window(-7, y-29, 16, 6, trim=BLUE)
        p.panel(-13, y-43, 31, 9, TEAL)
        p.line([(0, y-44), (0, y-62)], TILE[1], 2)
        p.poly([(0, y-61), (12, y-58), (0, y-54)], RED[3])
        p.line([(0, y-57), (-15, y-40)], STONE[4])
        p.line([(1, y-54), (24, y-27)], STONE[1])
        for u in (-19, 17):
            p.oval(u, -13, 9, 9, TILE[0])
            p.oval(u+2, -11, 5, 5, TEAL[2])
            p.box(u+1, -12, 3, 1, STONE[3])
        p.lantern(13, y-31, RED, 6)
    else:
        p.line([(-15, y-5), (16, y-h-5)], WOOD[4], 2)
        p.line([(11, y-h-1), (18, y-h-7)], WOOD[2], 4)


def dock(p):
    p.block(-29, -8, 53, 8, 8, WOOD)
    for x in range(-25, 23, 7):
        p.line([(x, -8), (x+7, -15)], WOOD[1])
        p.box(x+1, -10, 2, 1, WOOD[4])
    for x, y in [(-28, -11), (25, -11), (-22, -2), (20, 1)]:
        p.panel(x, y-13, 6, 15, WOOD)
        p.box(x, y-8, 6, 2, GOLD[3])


def crate(p, x=0, y=0, kind='empty'):
    p.shadow(x-13, y-3, 32, 6)
    p.block(x-13, y-12, 25, 12, 5, WOOD)
    p.panel(x-12, y-12, 23, 10, WOOD, 5)
    p.poly([(x-10, y-13), (x-6, y-16), (x+13, y-16), (x+9, y-13)], WOOD[0])
    if kind != 'empty':
        colors = {'fish': BLUE, 'fruit': MAPLE, 'greens': MOSS}[kind]
        for dx, dy in [(-8, -16), (-4, -18), (1, -16), (5, -18), (9, -16)]:
            p.oval(x+dx, y+dy, 6, 4, colors[2])
            p.box(x+dx+1, y+dy, 2, 1, colors[4])
        if kind == 'fish':
            p.box(x-6, y-14, 1, 1, BLUE[0])
            p.box(x+4, y-14, 1, 1, BLUE[0])


def net(p):
    p.shadow(-23, -4, 55, 10)
    p.poly([(-25, -2), (-17, -14), (-9, -17), (6, -12), (16, -16), (24, -8), (14, 2), (-11, 4)], TEAL[1])
    for x in range(-17, 19, 5):
        p.line([(x, -13+abs(x)//7), (x-6, -4), (x-3, 0)], TEAL[3])
        p.line([(x-2, -11), (x+4, -6), (x+1, 0)], TEAL[2])
    for x, y in [(-20, -8), (-8, -15), (6, -12), (20, -11), (9, 0), (-11, 1)]:
        p.oval(x-2, y-2, 5, 4, RED[1])
        p.box(x-1, y-2, 2, 1, GOLD[4])


def umbrella(p, ramp):
    p.shadow(-16, -4, 39, 8)
    p.plank(-2, -44, 3, 45)
    p.poly([(-29, -28), (-23, -36), (0, -49), (24, -35), (29, -27), (20, -25), (-19, -25)], ramp[0])
    for i, (a, b) in enumerate([(-27, -16), (-16, -6), (-6, 6), (6, 16), (16, 27)]):
        p.poly([(0, -48), (a, -28), (b, -27)], ramp[2+i%2])
        p.line([(0, -47), (a, -28)], ramp[4])
    p.box(-1, -50, 3, 3, ramp[0])


def beach_find(p, kind):
    if kind == 'tideline':
        for x, y, size in [(-16, 0, 6), (7, -2, 8), (15, 1, 4), (-2, -4, 5)]:
            p.oval(x, y-3, size, 5, PLASTER[2])
            p.oval(x+1, y-3, size-2, 3, PLASTER[4])
            p.box(x+size//2, y-1, 1, 2, SAKURA[2])
    elif kind == 'driftwood':
        p.shadow(-26, -4, 58, 8)
        p.line([(-23, -3), (-12, -7), (5, -5), (23, -12)], WOOD[0], 6)
        p.line([(-23, -5), (-13, -8), (5, -7), (23, -14)], PLASTER[2], 3)
        p.line([(0, -6), (12, 0), (20, 0)], WOOD[2], 3)
        p.line([(-14, -8), (-11, -15), (-8, -17)], PLASTER[2], 2)
    else:
        for x, y in [(-8, -1), (7, 2), (12, -7)]:
            p.oval(x-6, y-8, 12, 10, RED[1])
            p.oval(x-5, y-7, 9, 7, RED[3])
            p.box(x-4, y-7, 4, 2, GOLD[4])
            p.line([(x+3, y-6), (x+9, y-10)], GOLD[3])


def bamboo(p, winter=False):
    ramp = SNOW if winter else REED
    p.shadow(-22, -4, 52, 9)
    for x, h, tilt in [(-18, 54, -10), (-10, 81, -6), (0, 70, 4), (7, 94, 7), (15, 66, 12)]:
        p.line([(x, 1), (x+tilt, -h)], ramp[0], 5)
        p.line([(x-1, 0), (x+tilt-1, -h)], ramp[2], 3)
        for y in range(-13, -h+3, -11):
            u = x+int(tilt*-y/h)
            p.box(u-2, y, 4, 1, ramp[4])
            if y < -30:
                v = -1 if y%2 == 0 else 1
                p.line([(u, y), (u+v*11, y-8)], MOSS[1])
                for i in range(1, 4):
                    p.poly([(u+i*v*2, y-i), (u+(i+3)*v*3, y-i*3-3),
                            (u+(i+2)*v*3, y-i*3+2)], ramp[2+i%2])


def fallen_log(p, kind):
    if kind == 'stump':
        p.shadow(-17, -4, 39, 8)
        p.poly([(-17, 1), (-11, -7), (-10, -20), (11, -20), (11, -8), (18, 1), (6, 0), (0, 3), (-6, 0)], WOOD[0])
        p.box(-9, -18, 19, 16, WOOD[2])
        p.oval(-12, -24, 25, 12, WOOD[1])
        p.oval(-10, -23, 21, 9, WOOD[4])
        p.oval(-7, -21, 15, 5, WOOD[3])
        p.oval(-3, -20, 7, 3, WOOD[2])
        for x in (-6, -2, 4, 8):
            p.box(x, -13, 1, 10, WOOD[1])
    else:
        p.shadow(-26, -3, 57, 7)
        p.block(-24, -14, 43, 15, 7, WOOD)
        p.oval(11, -17, 15, 18, WOOD[0])
        p.oval(13, -15, 12, 14, WOOD[3])
        p.oval(15, -13, 8, 10, WOOD[2])
        p.oval(17, -11, 4, 6, WOOD[4])
        for x in (-23, -11, 2):
            p.box(x, -9, 10, 1, WOOD[1])
        p.foliage(-5, -17, 13, 4, MOSS)


def ground_plant(p, kind, ramp):
    if kind == 'bush':
        p.shadow(-19, -3, 42, 9)
        for x, y, r in [(-11, -9, 10), (11, -9, 9), (0, -15, 12)]:
            p.foliage(x, y, r, r*2//3, MOSS)
            for dx, dy in [(-5, -2), (0, -6), (3, 3)]:
                p.oval(x+dx-2, y+dy-2, 6, 5, ramp[1])
                p.oval(x+dx-2, y+dy-2, 4, 3, ramp[3])
                p.box(x+dx, y+dy, 1, 1, ramp[4])
    elif kind == 'mushrooms':
        for x, y, w in [(-8, 1, 9), (5, -2, 12), (13, 1, 6), (-2, -6, 6)]:
            p.box(x-1, y-7, 3, 7, PLASTER[2])
            p.box(x-1, y-6, 1, 5, PLASTER[4])
            p.oval(x-w//2, y-11, w, 6, ramp[1])
            p.oval(x-w//2+1, y-11, w-2, 4, ramp[3])
            p.box(x-1, y-10, 2, 1, ramp[4])
    elif kind == 'leaves':
        for _ in range(29):
            x, y = p.rng.randint(-15, 16), p.rng.randint(-7, 3)
            p.line([(x-1, y), (x+1, y-1)], p.rng.choice(ramp[1:]))
    else:
        bloom = ramp if kind != 'grass' else None
        p.shoots(0, 0, 19 if kind == 'grass' else 12, 30, MOSS if bloom else ramp, bloom)


def rocks(p, kind):
    if kind == 'cliff':
        p.rock(-29, -3, 47, 40)
        p.rock(-2, 0, 36, 31)
        p.rock(-40, 2, 25, 16)
        p.foliage(-14, -43, 9, 4, MOSS)
        p.foliage(11, -30, 9, 4, MOSS)
    elif kind == 'snow':
        p.rock(-16, 0, 29, 21, SNOW)
        p.rock(6, 2, 17, 10, SNOW)
    elif kind == 'stepping':
        flagstone(p, -3, -6, 12, 6)
        flagstone(p, 6, -1, 11, 5)
        flagstone(p, -4, 4, 14, 6)
    else:
        p.rock(-17, 0, 33, 24)
        p.rock(7, 2, 13, 10)
        p.foliage(-6, -23, 8, 4, MOSS)
        p.foliage(2, -20, 9, 4, MOSS)


def fence(p, kind):
    if kind == 'stone':
        p.block(-16, -16, 32, 17, 4, STONE)
        for x, y in [(-15, -11), (-10, -6), (-5, -11), (0, -6), (5, -11), (10, -6)]:
            p.box(x, y, 8, 1, STONE[1])
            p.box(x, y-3, 1, 3, STONE[1])
            p.box(x+2, y-3, 4, 1, STONE[3])
        p.foliage(-8, -18, 7, 3, MOSS)
    else:
        ramp = REED if kind == 'bamboo' else WOOD
        for y in (-21, -10):
            p.plank(-16, y, 32, 5, ramp)
        for x in (-13, 8):
            p.plank(x, -26, 5, 27, ramp)
            if kind == 'bamboo':
                for y in (-20, -10):
                    p.box(x, y, 5, 2, WOOD[1])


def rice(p, stage):
    ramp = GOLD if stage == 'ripe' else REED
    p.poly([(-16, 5), (-17, -7), (-8, -12), (14, -12), (18, -5), (15, 5)], TEAL[1])
    p.poly([(-15, 4), (-15, -6), (-8, -11), (13, -11), (16, -4), (14, 4)], TEAL[2])
    for x, y in [(-12, -4), (-1, -4), (10, -5), (-8, 2), (5, 2)]:
        p.box(x-2, y+1, 6, 1, TEAL[4])
        p.shoots(x, y, 16 if stage != 'seedlings' else 7, 8, ramp, None, 6)
        if stage == 'ripe':
            p.oval(x+3, y-13, 4, 5, GOLD[4])


def crop(p, kind):
    for x, y in [(-10, 0), (1, -5), (11, 1)]:
        p.oval(x-7, y-3, 15, 6, WOOD[1])
        if kind in ('cabbage', 'pumpkin'):
            ramp = MOSS if kind == 'cabbage' else MAPLE
            for dx, dy, w in [(0, 0, 11), (-3, -2, 7), (2, -3, 7), (0, -4, 8)]:
                p.oval(x+dx-w//2, y+dy-8, w, 8, ramp[1])
                p.oval(x+dx-w//2+1, y+dy-8, w-2, 6, ramp[3])
            p.box(x-1, y-13, 3, 2, MOSS[3])
        elif kind == 'daikon':
            p.poly([(x-4, y-7), (x+4, y-7), (x+1, y), (x-1, y+1)], PLASTER[4])
            p.shoots(x, y-7, 12, 12, MOSS, None, 6)
        else:
            p.shoots(x, y, 17, 10, MOSS, None, 6)
            for dy in (-6, -11):
                p.oval(x-3, y+dy, 5, 4, RED[3])


def farm_prop(p, kind):
    if kind == 'scarecrow':
        p.shadow(-5, -3, 16, 6)
        p.plank(-2, -44, 4, 45)
        p.line([(-26, -36), (23, -38)], GOLD[2], 4)
        p.poly([(-21, -40), (-10, -43), (11, -43), (22, -40), (20, -31), (10, -33),
                (9, -19), (-10, -19), (-10, -33), (-20, -30)], BLUE[1])
        p.line([(-20, -39), (-10, -41), (11, -42), (21, -39)], BLUE[3], 2)
        p.oval(-7, -54, 14, 15, PLASTER[2])
        p.oval(-6, -53, 11, 12, PLASTER[4])
        p.box(-3, -47, 2, 1, WOOD[1])
        p.box(2, -47, 2, 1, WOOD[1])
        p.poly([(-13, -49), (-5, -59), (5, -59), (14, -49)], GOLD[2])
        p.line([(-11, -49), (-4, -58), (4, -58)], GOLD[4])
    elif kind == 'hay':
        for x, y in [(-16, 0), (5, 0), (-6, -10)]:
            p.block(x, y-9, 19, 10, 6, GOLD)
            p.box(x+6, y-9, 2, 8, WOOD[1])
            p.line([(x+6, y-10), (x+11, y-14)], WOOD[1])
            p.box(x+12, y-6, 5, 1, GOLD[4])
    elif kind == 'waterwheel':
        p.shadow(-31, -4, 67, 9)
        p.block(-27, -11, 54, 12, 6, STONE)
        p.oval(-29, -59, 57, 55, WOOD[0])
        p.oval(-27, -58, 53, 51, WOOD[3])
        p.oval(-23, -54, 45, 43, WOOD[1])
        p.oval(-21, -52, 41, 39, (0, 0, 0, 0))
        for xy in [[(-25, -31), (24, -32)], [(0, -56), (0, -8)],
                   [(-18, -49), (18, -14)], [(-18, -14), (18, -49)]]:
            p.line(xy, WOOD[0], 4)
            p.line([(x-1, y-1) for x, y in xy], WOOD[3], 2)
        p.oval(-6, -38, 13, 13, WOOD[2])
        p.oval(-4, -36, 9, 9, GOLD[3])
    else:
        p.oval(-19, -13, 35, 15, WOOD[1])
        p.oval(-17, -14, 32, 11, WOOD[3])
        p.oval(-15, -13, 27, 8, TEAL[2])
        p.oval(-14, -12, 22, 4, TEAL[4])
        p.line([(-13, -1), (8, 0), (15, -4)], WOOD[0])


def bench(p, kind):
    ramp = STONE if kind == 'stone' else WOOD
    p.shadow(-20, -3, 44, 7)
    for x in (-16, 13):
        p.panel(x, -12, 6, 12, ramp)
    if kind == 'back':
        for x in (-17, 14):
            p.plank(x, -28, 4, 19)
        p.plank(-19, -27, 41, 6)
        p.plank(-19, -20, 41, 4)
    p.block(-21, -13, 42, 6, 6, ramp)
    p.box(-15, -16, 34, 1, ramp[4])


def stall(p, kind, ramp):
    p.shadow(-34, -4, 73, 9)
    for x in (-29, 26):
        p.plank(x, -56, 5, 56)
    p.block(-31, -17, 61, 17, 6, WOOD)
    p.panel(-29, -13, 57, 10, ramp, 9)
    for x, contents in [(-18, kind), (10, kind)]:
        if kind == 'tea':
            p.urn(x, -20, 11, 16, TEAL)
            p.urn(x+10, -20, 8, 9, SNOW)
        else:
            crate(p, x, -18, contents)
    p.poly([(-36, -42), (-27, -61), (27, -61), (35, -42)], ramp[0])
    pale = PLASTER if kind != 'tea' else ramp
    for i in range(7):
        colors = ramp if i%2 == 0 else pale
        t, b = -27+i*8, -35+i*10
        for v in range(18):
            left = round(t+(b-t)*v/17)
            for u in range(9+round(v/17)):
                light = 30-9*(u/9)**2-5*(v/17)**2+3*(u in (1, 2))
                p.box(left+u, v-60, 1, 1, tone(colors, light))
        p.line([(t+1, -59), (b+1, -44)], colors[4])
        p.oval(b, -46, 10, 9, colors[1])
        p.box(b+1, -45, 8, 4, colors[3])
    shade_rect(p, -31, -38, 63, 11)
    p.panel(-9, -17, 19, 10, CHESTNUT)
    p.box(-6, -14, 12, 1, GOLD[4])
    p.box(-4, -12, 8, 1, GOLD[3])
    if kind != 'tea':
        p.lantern(27, -37, RED, 6)
    if kind == 'tea':
        p.lantern(-25, -38, GOLD, 7)
        p.lantern(25, -38, GOLD, 7)


def sign(p, kind):
    if kind == 'sandwich':
        p.line([(-8, -1), (1, -29), (12, -1)], WOOD[1], 4)
        p.panel(-15, -29, 24, 24, WOOD)
        p.panel(-12, -25, 18, 15, MOSS)
        for y, w in [(-22, 10), (-18, 8), (-15, 11)]:
            p.box(-9, y, w, 1, PLASTER[4])
    else:
        p.plank(-3, -45, 6, 46)
        for y, direction in [(-44, 1), (-33, -1)]:
            p.poly([(-17*direction, y), (12*direction, y), (18*direction, y+4),
                    (12*direction, y+8), (-17*direction, y+8)], WOOD[1])
            p.box(-11, y+2, 21, 1, WOOD[4])
            p.box(-7, y+5, 12, 1, PLASTER[4])


def vending(p):
    p.shadow(-16, -3, 35, 7)
    p.block(-14, -47, 27, 47, 5, RED)
    p.panel(-12, -43, 22, 28, BLUE)
    for y in (-38, -30, -22):
        for i, color in enumerate((TEAL, GOLD, RED, SNOW)):
            p.box(-9+i*4, y, 3, 5, color[3])
            p.box(-9+i*4, y, 2, 1, color[4])
        p.box(-10, y+5, 17, 1, STONE[2])
    p.panel(-9, -10, 15, 5, RED)
    p.box(7, -15, 3, 3, GOLD[4])


def postbox(p):
    p.shadow(-12, -3, 27, 6)
    p.panel(-5, -21, 10, 22, RED)
    p.block(-12, -37, 23, 20, 4, RED)
    p.box(-8, -31, 15, 2, RED[0])
    p.box(-3, -26, 7, 1, SNOW[4])
    p.box(-1, -24, 3, 1, SNOW[4])
    p.box(0, -24, 1, 4, SNOW[4])


def festive(p, kind):
    if kind == 'banner':
        p.plank(-10, -53, 3, 53)
        p.plank(-13, -52, 28, 3)
        p.poly([(-7, -48), (13, -48), (13, -13), (9, -16), (3, -13), (-7, -14)], RED[2])
        p.box(-6, -46, 2, 30, RED[4])
        p.oval(-1, -40, 9, 9, GOLD[4])
        for y in (-27, -23, -19):
            p.box(1, y, 6, 1, GOLD[4])
    else:
        for x in (-32, 30):
            p.plank(x, -49, 4, 50)
        p.line([(-30, -48), (-14, -43), (0, -41), (14, -43), (32, -48)], WOOD[0])
        for x, y in [(-27, -43), (-14, -39), (0, -37), (14, -39), (27, -43)]:
            p.lantern(x, y, RED if x else GOLD, 10)


def picnic(p):
    p.poly([(-24, 3), (-17, -13), (26, -13), (24, 3)], RED[1])
    for y in range(-12, 3):
        for x in range(-18+y//3, 25):
            p.box(x, y, 1, 1, [RED[3], RED[2], PLASTER[3]][(x//3+y//3)%3])
    p.block(-5, -9, 17, 10, 4, GOLD)
    p.line([(-2, -12), (0, -18), (9, -18), (13, -12)], WOOD[2], 2)


def textile(p, kind, ramp):
    if kind == 'futon':
        p.shadow(-16, -7, 38, 12)
        p.poly([(-18, 1), (-17, -35), (-11, -40), (16, -40), (18, -33), (17, 0)], WOOD[0])
        p.panel(-16, -37, 33, 37, SNOW)
        p.panel(-11, -34, 22, 9, PLASTER)
        p.panel(-15, -25, 32, 24, ramp)
        for x in range(-12, 15, 6):
            p.box(x, -22, 1, 17, ramp[3])
            p.box(x+2, -14, 2, 2, ramp[4])
        p.box(-13, -23, 28, 2, PLASTER[4])
    elif kind == 'rug':
        p.poly([(-22, 3), (-16, -21), (22, -21), (21, 3)], ramp[0])
        p.poly([(-20, 2), (-15, -20), (21, -20), (20, 2)], ramp[2])
        p.line([(-14, -18), (19, -18), (18, 0), (-17, 0), (-14, -18)], ramp[4])
        for y in range(-15, 0, 4):
            for x in range(-10+(y%2)*2, 17, 5):
                p.line([(x, y), (x+2, y+1), (x, y+2), (x-2, y+1), (x, y)], ramp[3])
    else:
        p.shadow(-12, -3, 26, 7)
        p.poly([(-12, -3), (-9, -9), (11, -9), (13, -3), (10, 1), (-10, 1)], ramp[0])
        p.poly([(-11, -4), (-8, -8), (10, -8), (12, -4), (9, -1), (-9, -1)], ramp[3])
        p.line([(-8, -4), (-3, -5), (2, -4), (9, -5)], ramp[4])


def table(p, kind):
    w = 32 if kind == 'stool' else 46
    p.shadow(-w//2-2, -3, w+10, 8)
    for x in (-w//2+3, w//2-6):
        p.plank(x, -9, 5, 10)
    if kind == 'round':
        p.oval(-w//2, -25, w, 20, WOOD[0])
        p.oval(-w//2+1, -25, w-2, 17, WOOD[2])
        p.oval(-w//2+2, -24, w-6, 13, WOOD[3])
        for v in range(-23, -11):
            reach = round(19*(1-((v+17)/7)**2)**.5)
            for u in range(-reach, reach):
                p.box(u, v, 1, 1, tone(WOOD, 30-(v+23)*.6+p.rng.uniform(-2, 2)))
        p.line([(-16, -16), (15, -16)], WOOD[2])
        p.line([(-12, -20), (8, -20)], WOOD[4])
    else:
        p.block(-w//2, -13, w, 7, 8, GOLD if kind == 'stool' else WOOD)
        p.line([(-w//2+8, -18), (w//2, -18)], WOOD[3])
        p.line([(-w//2+5, -15), (w//2-3, -15)], WOOD[4])


def shelving(p, kind):
    w = 30 if kind == 'pantry' else 48
    x = -w//2
    p.shadow(x-2, -4, w+9, 7)
    p.block(x, -47, w, 47, 5, WOOD if kind != 'grocery' else STONE)
    p.box(x+3, -45, w-6, 39, WOOD[0] if kind != 'grocery' else STONE[0])
    for y in (-32, -20, -8):
        p.panel(x+1, y, w-2, 4, WOOD if kind != 'grocery' else STONE)
        if kind != 'empty':
            for i, u in enumerate(range(x+4, -x-6, 7)):
                ramp = (GOLD, TEAL, RED, SNOW, MOSS, SAKURA)[(i+abs(y))%6]
                h = p.rng.randint(5, 10)
                p.panel(u, y-h, 6, h, ramp)
                p.box(u+1, y-4, 4, 1, PLASTER[4])


def kitchen_fit(p, kind):
    w = 33 if kind != 'counter' else 49
    p.shadow(-w//2, -3, w+7, 6)
    p.block(-w//2, -19, w, 20, 6, SNOW if kind == 'sink' else WOOD, TEAL if kind == 'sink' else WOOD)
    p.panel(-w//2+2, -15, w-4, 12, TEAL if kind == 'sink' else WOOD, 11)
    for x in range(-w//2+7, w//2-3, 11):
        p.box(x, -11, 4, 1, SNOW[4] if kind == 'sink' else GOLD[4])
    if kind == 'sink':
        p.oval(-10, -24, 24, 7, STONE[1])
        p.oval(-8, -23, 20, 5, BLUE[3])
        p.line([(2, -24), (2, -33), (8, -33), (8, -29)], STONE[0], 3)
        p.line([(2, -25), (2, -33), (8, -33)], STONE[4])
    elif kind == 'stove':
        for x in (-10, 5):
            p.oval(x, -24, 11, 5, STONE[0])
            p.oval(x+2, -23, 7, 3, STONE[3])
        p.panel(-12, -16, 24, 12, STONE)
        p.box(-8, -12, 16, 6, STONE[1])


def kettle(p, kind):
    p.shadow(-11, -3, 27, 7)
    if kind == 'tea':
        p.oval(2, -20, 13, 13, TEAL[1])
        p.oval(4, -18, 9, 9, (0, 0, 0, 0))
        p.oval(-13, -18, 24, 18, TEAL[0])
        p.oval(-12, -17, 21, 15, TEAL[2])
        p.oval(-12, -16, 13, 10, TEAL[3])
        p.oval(-8, -20, 15, 6, TEAL[3])
        p.box(-2, -21, 4, 3, TEAL[1])
        p.poly([(-12, -10), (-19, -18), (-15, -18), (-9, -13)], TEAL[2])
        p.urn(13, 1, 8, 8, SNOW)
    elif kind == 'sake':
        p.urn(-6, -1, 15, 23, PLASTER)
        p.box(-10, -13, 8, 6, BLUE[3])
        p.urn(7, 1, 9, 7, GOLD)
        p.urn(14, 0, 8, 6, GOLD)
    else:
        for x, y, w in [(-9, 0, 10), (2, 0, 12), (11, -1, 8)]:
            p.panel(x-3, y-8, w, 8, TEAL if x > 0 else SNOW)
            p.oval(x-3, y-10, w, 5, SNOW[4])
            p.oval(x-1, y-9, w-4, 3, TEAL[1])


def potted(p, kind, ramp):
    p.shadow(-10, -3, 24, 7)
    p.urn(0, 0, 18, 15, ramp)
    if kind == 'bonsai':
        p.line([(0, -12), (1, -20), (-6, -27), (-3, -33)], WOOD[1], 3)
        p.foliage(-6, -28, 10, 4, MOSS)
        p.foliage(6, -23, 8, 4, MOSS)
        p.foliage(-3, -35, 7, 4, MOSS)
    else:
        p.shoots(0, -12, 18, 19, MOSS, SAKURA if kind == 'flower' else None, 9)


def lamp(p, kind):
    if kind == 'floor':
        p.shadow(-8, -4, 22, 7)
        p.panel(-8, -5, 16, 6, WOOD)
        p.plank(-1, -36, 3, 32)
        p.poly([(-10, -25), (-8, -40), (8, -40), (12, -25)], WOOD[0])
        p.poly([(-9, -26), (-7, -39), (7, -39), (10, -26)], GOLD[4])
        p.line([(0, -39), (0, -26)], GOLD[2])
    else:
        p.box(-8, -22, 16, 23, WOOD[0])
        p.box(-6, -21, 12, 17, GOLD[3])
        p.box(-5, -20, 5, 15, GOLD[4])
        for y in (-17, -11):
            p.box(-7, y, 14, 1, WOOD[1])
        p.box(-1, -21, 1, 17, WOOD[2])
        p.panel(-9, -24, 18, 4, WOOD)


def screen(p):
    for i in range(3):
        x, y = -32+i*22, -39+(i%2)*4
        p.panel(x, y, 23, 38, WOOD)
        p.box(x+2, y+2, 19, 29, PLASTER[3] if i%2 else PLASTER[4])
        for u in (x+7, x+13, x+19):
            p.box(u, y+2, 1, 29, WOOD[2])
        for v in (y+8, y+15, y+22, y+30):
            p.box(x+2, v, 19, 1, WOOD[2])
