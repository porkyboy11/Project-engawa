"""Traditional eaves, entrance bays and planting, drawn relative to the doorstep."""
from math import sin
from grove import GREEN, PINK, LILAC, AMBER, ICE, plume
from joinery import shade_rect, tone
from locale_pixels import GOLD, TILE, RED, WOOD, STONE, PLASTER, TEAL

SLATE = ('#161c32', '#263047', '#3e556d', '#708899', '#b2c8c1')
LACQUER = ('#341328', '#68202a', '#b63424', '#eb572e', '#ffac55')
COPPER = ('#162435', '#203943', '#32605e', '#579383', '#a6c49b')
CHESTNUT = ('#271926', '#49242a', '#764131', '#b06a40', '#eba967')


def vine(p, x, y, w, length, flowers=PINK):
    for i in range(w):
        u = x+i
        reach = round(length*(.5+.33*sin(i*.35)+.17*sin(i*.61)))
        if p.rng.random() < .32:
            p.line([(u, y), (u+1, y+reach)], GREEN[0])
            for j in range(0, reach, 2):
                a = u+p.rng.choice((-1, 1))
                p.oval(a-1, y+j, 4, 3, GREEN[1])
                p.box(a, y+j, 2, 2, GREEN[p.rng.randint(3, 6)])
                if p.rng.random() < .19:
                    p.box(a, y+j, 2, 2, flowers[6])
                    p.box(a, y+j, 1, 1, flowers[9])
    for u in range(x, x+w, 5):
        plume(p, u, y, 5, 3, GREEN, .4)


def shrub(p, x, y, size, flowers=PINK):
    for dx, dy, scale in [(-.52, -.45, .56), (.43, -.43, .61), (0, -.9, .65)]:
        u, v = x+round(dx*size), y+round(dy*size)
        r = round(scale*size)
        plume(p, u, v, r, max(3, r*2//3), GREEN, -.5)
        for _ in range(r//2):
            a, b = u+p.rng.randint(-r, r), v+p.rng.randint(-r//2, 0)
            p.oval(a-1, b-1, 4, 3, flowers[2])
            p.box(a-1, b-1, 3, 2, flowers[6])
            p.box(a, b-1, 1, 1, flowers[9])


def column(p, x, top, bottom, width, ramp, ornate=False, lean=0):
    for v in range(top, bottom):
        u = x+round(lean*(bottom-v)/(bottom-top))
        for i in range(width):
            t = i/width
            level = 11+21*sin(3.14*t)**.7-10*t-9*(v-top < 5)
            if i == 2:
                level += 8
            if i == width-1:
                level -= 6
            p.box(u+i-width//2, v, 1, 1, tone(ramp, level+p.rng.uniform(-2, 2)))
    for v, u in [(top+2, x+lean), (bottom-5, x)]:
        p.panel(u-width//2-1, v, width+2, 5, TILE if ornate else CHESTNUT)
        if ornate:
            p.box(u-width//2, v+1, width, 1, GOLD[3])
            p.box(u-1, v+2, 2, 2, GOLD[4])


def brackets(p, x, y, width, ramp, ornate=False):
    p.panel(x, y, width, 6, ramp)
    for i in range(x+2, x+width-3, 5):
        p.box(i, y, 3, 4, tone(ramp, 9))
        p.box(i, y+2, 2, 2, tone(ramp, 29))
        p.box(i, y+2, 2, 1, GOLD[3] if ornate else ramp[3])
    for u in (x+6, x+width-7):
        for v in range(3):
            p.panel(u-6+v*2, y+4+v*2, 13-v*4, 4, ramp)


def gable(p, x, y, radius, rise, roof, wood, ornate=False):
    # A triangular front truss below a foreshortened projecting roof.
    shade_rect(p, x-radius+3, y, radius*2, 12)
    p.poly([(x-radius, y), (x, y-rise), (x+radius, y)], wood[0])
    p.poly([(x-radius+5, y-1), (x, y-rise+4), (x+radius-5, y-1)], PLASTER[2])
    for u in range(-radius+6, radius-5, 5):
        height = round((rise-3)*(1-abs(u)/(radius-4)))
        p.box(x+u, y-height, 2, height, wood[1])
    p.panel(x-2, y-rise+2, 5, rise, wood)
    for sign in (-1, 1):
        for i in range(radius+1):
            v = y-rise+round(rise*(i/radius)**.82)
            u = x+i*sign
            for j in range(11):
                value = (10, 23, 26, 16, 18, 29, 20, 15, 34, 22, 8)[j]
                p.box(u, v-10+j, 1, 1, tone(roof, value-5*sign-4*(i%4 == 0)))
            p.box(u, v, 1, 3, wood[0])
            p.box(u, v+1, 1, 1, GOLD[3] if ornate else wood[4])
        p.oval(x+radius*sign-3, y-4, 7, 7, roof[0])
        p.oval(x+radius*sign-2, y-3, 4, 4, GOLD[3] if ornate else roof[3])
    p.panel(x-3, y-rise-12, 7, 10, roof)
    brackets(p, x-radius+4, y, radius*2-8, wood, ornate)
    if ornate:
        p.oval(x-5, y-11, 11, 11, GOLD[0])
        p.oval(x-4, y-10, 9, 9, GOLD[3])
        p.oval(x-2, y-8, 5, 5, wood[1])
        p.box(x, y-6, 2, 2, GOLD[4])


def veranda(p, x, y, width, ramp=CHESTNUT):
    p.panel(x, y, width, 10, ramp)
    for i in range(3):
        p.box(x+1, y+i*2+1, width-2, 1, tone(ramp, 31-i*2))
    for u in range(x+4, x+width-3, 12):
        p.box(u, y+6, 4, 5, ramp[0])
        p.box(u, y+7, 2, 3, ramp[2])


def railing(p, x, y, width, ramp):
    for i in range(0, width, 4):
        p.box(x+i, y-10, 2, 10, ramp[0])
        p.box(x+i, y-10, 1, 9, ramp[3])
    for v in (-11, -5):
        p.panel(x-1, y+v, width+3, 4, ramp)
    for u in (x, x+width-2):
        p.panel(u-1, y-13, 5, 14, ramp)
        p.oval(u-1, y-16, 5, 5, GOLD[1])
        p.box(u, y-15, 2, 2, GOLD[4])


def steps(p, y, width, count):
    for i in range(count):
        w = width+i*4
        p.panel(-w//2, y+i*3, w, 4, STONE)
        for u in range(-w//2+3, w//2-2):
            p.box(u, y+i*3+1, 1, 1, tone(STONE, p.rng.randint(28, 36)))


def rope(p, half, y):
    for u in range(-half, half+1):
        v = y+round(6*(1-(u/half)**2))
        p.box(u, v, 1, 4, GOLD[0])
        p.box(u, v, 1, 2, GOLD[2+u%3])
        if u % max(5, half//2) == 0 and abs(u) < half:
            p.line([(u, v+3), (u-2, v+6), (u+1, v+6), (u-1, v+9)], '#ffedc8', 2)
        elif u%5 == 1:
            p.box(u, v+3, 1, 3, GOLD[2])


def domestic_details(p, style):
    cedar = style == 'cedar'
    if style == 'harbour':
        brackets(p, -68, -64, 111, CHESTNUT)
        p.panel(-62, -56, 44, 5, WOOD)
        p.panel(23, -56, 23, 5, WOOD)
        shade_rect(p, 23, -51, 23, 7)
        shade_rect(p, -60, -51, 40, 7)
        for u in (-65, -21, 21, 47):
            column(p, u, -61 if u != 47 else -48, -10, 5, CHESTNUT)
        # A small loft window overlooking the sea.
        p.panel(-44, -94, 31, 20, CHESTNUT, 5)
        p.window(-39, -91, 21, 11, True, True, CHESTNUT)
        gable(p, -29, -95, 22, 9, SLATE, CHESTNUT)
        p.roof(-26, -62, 53, 12, SLATE, 6)
        for u in (-15, 15):
            p.lantern(u, -44, GOLD, 6)
        vine(p, 53, -48, 25, 9, LILAC)
        vine(p, -66, -61, 10, 14)
        shrub(p, -60, -3, 13, LILAC)
        shrub(p, 80, -3, 7)
    elif cedar:
        brackets(p, -65, -72, 134, CHESTNUT)
        p.roof(-71, -65, 151, 16, RED, 8)
        for u in (-65, -18, 18, 66):
            column(p, u, -48, -11, 5, CHESTNUT)
        gable(p, 0, -56, 31, 21, RED, CHESTNUT)
        for u in (-24, 24):
            p.line([(u, -51), (u, -43)], CHESTNUT[0])
            p.lantern(u, -42, RED, 8)
        vine(p, -64, -46, 12, 9, AMBER)
        shrub(p, 49, -3, 10, PINK)
        shrub(p, -61, -4, 10, AMBER)
    else:
        brackets(p, -65, -56, 137, CHESTNUT)
        if style == 'farmhouse':
            for u in (-48, 45):
                p.panel(u, -91, 17, 13, CHESTNUT, 3)
                p.roof(u-3, -96, 23, 6, CHESTNUT, 3)
            for u in (-63, -20, 21, 68):
                column(p, u, -49, -10, 5, CHESTNUT)
            p.lantern(15, -39, GOLD)
        else:
            gable(p, 0, -48, 24, 16, SLATE, CHESTNUT)
        if style == 'winter':
            for x, y, span in [(-58, -113, 130), (-71, -61, 44), (25, -61, 58), (-19, -9, 8), (25, -7, 47)]:
                for u in range(span):
                    h = round(3+sin(u*.32)+sin(u*.73)+p.rng.random()*2)
                    p.box(x+u, y-h+2, 1, h, ICE[6])
                    p.box(x+u, y-h+2, 1, h-2, ICE[8])
                    if y == -61 and p.rng.randrange(6) == 0:
                        p.box(x+u, y+2, 1, p.rng.randint(3, 8), ICE[7])
            for x in (-64, 62):
                plume(p, x, -7, 11, 7, ICE)
            p.lantern(18, -37, RED)
        if style == 'plaster':
            for x in (-61, 17):
                p.roof(x, -51, 48, 8, SLATE, 6)
                railing(p, x+5, -13, 38, CHESTNUT)
        if style != 'winter':
            shrub(p, 65, -3, 11, AMBER)
            vine(p, -60, -52, 16, 14)
    steps(p, -9, 24, 3)
