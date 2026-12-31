"""Buildings and shrine structures for Engawa's locale palette."""

from architecture import (CHESTNUT, COPPER, LACQUER, SLATE, brackets, column, domestic_details,
                          gable, railing, rope, shrub, steps, veranda, vine)
from joinery import shade_rect, tone
from grove import GREEN, LILAC, plume
from locale_pixels import BLUE, GOLD, INK, MAPLE, MOSS, PLASTER, RED, SNOW, STONE, TEAL, TILE, WOOD


def foundation(p, x, y, w, rise=12):
    p.shadow(x-4, y-5, w+8, 11)
    p.panel(x, y-rise, w, rise+1, STONE)
    for i in range(x+4, x+w-7, 16):
        p.box(i, y-rise+3, 1, rise-5, STONE[1])
        p.box(i+2, y-4, 6, 1, STONE[3])


def wall(p, x, y, w, h, ramp=PLASTER, timber=WOOD, slats=False):
    p.box(x, y, w, h, ramp[0])
    for v in range(1, h-1):
        for u in range(1, w-1):
            light = 31-6*u/w-8*(v/h)**4+p.rng.uniform(-1.8, 1.8)
            if slats:
                light += (-10, 3, 0, -2, -3)[v%5]
            p.box(x+u, y+v, 1, 1, tone(ramp, light))
    for u in range(x+9, x+w-6, 12):
        p.box(u, y+6, 1, h-8, ramp[2])
    shade_rect(p, x, y, w, h//3, .85)
    for i in (x+1, x+w-5):
        p.plank(i, y+1, 4, h-2, timber)
    p.box(x+2, y+3, w-4, 4, ramp[1])


def door(p, x, y, w, h, ramp=WOOD, lattice=False):
    p.panel(x-3, y-3, w+6, h+4, ramp)
    p.panel(x, y, w, h, ramp, 4)
    p.window(x+2, y+2, w-4, h//2-1, lit=True, lattice=lattice, trim=ramp)
    p.box(x+w-5, y+h*2//3, 2, 3, GOLD[4])
    p.box(x-2, y+h, w+4, 2, STONE[1])


def noren(p, x, y, w, h, ramp=TEAL, panels=3):
    p.box(x-2, y-2, w+4, 2, WOOD[0])
    for i in range(panels):
        u, v = x+i*w//panels, x+(i+1)*w//panels-1
        p.poly([(u, y), (v-1, y), (v-1, y+h-2), (u+1, y+h), (u, y+h-1)], ramp[2])
        p.box(u, y+1, 1, h-1, ramp[1])
        p.box(u+2, y+2, 1, h-4, ramp[3])
        p.box(u+1, y+h-4, v-u-2, 1, ramp[4])


def flower_box(p, x, y, w, bloom=RED):
    p.shoots(x+w//2, y-4, 9, w-3, MOSS, bloom, max(5, w//3))
    p.panel(x, y-5, w, 6, WOOD, 7)


def cottage(p, style):
    """Draw at the shared front door anchor, including on the 176×160 live canvas."""
    if style == 'harbour':
        foundation(p, -71, -1, 156)
        wall(p, -70, -72, 147, 62)
        wall(p, 39, -51, 46, 41, TEAL, WOOD, True)
        p.window(-57, -48, 31, 22, lattice=True, trim=TEAL)
        p.window(26, -48, 17, 22, lattice=True, trim=TEAL)
        p.window(54, -40, 23, 21, lit=True, trim=WOOD)
        p.panel(-49, -135, 13, 24, STONE)
        for v in (-131, -126, -121):
            p.box(-48, v, 11, 1, STONE[1])
            p.box(-46+(v%2)*5, v+1, 1, 4, STONE[1])
        p.panel(-51, -138, 17, 5, SLATE)
        p.roof(-77, -116, 142, 49, SLATE, 20, 2)
        p.roof(42, -66, 47, 16, SLATE, 7)
        p.panel(-62, -21, 108, 11, WOOD, 6)
        door(p, -10, -46, 20, 37, TEAL, True)
        veranda(p, -63, -12, 138)
        flower_box(p, -57, -14, 30, GOLD)
        p.urn(69, -6, 13, 13, BLUE)
        p.shoots(69, -17, 9, 9, MOSS, None, 8)
    elif style == 'cedar':
        foundation(p, -69, -1, 146)
        wall(p, -69, -79, 146, 68, PLASTER, WOOD)
        wall(p, -64, -50, 131, 40, WOOD, WOOD, True)
        p.window(-59, -43, 29, 21, lit=True, lattice=True)
        p.window(30, -43, 29, 21, lattice=True)
        p.roof(-74, -113, 156, 39, RED, 15, 3)
        door(p, -10, -49, 20, 39, WOOD, True)
        veranda(p, -67, -12, 142)
    else:
        roof, siding, trim = {
            'farmhouse': (GOLD, PLASTER, WOOD),
            'plaster': (TILE, PLASTER, TILE),
            'winter': (BLUE, SNOW, TEAL),
        }[style]
        foundation(p, -68, -1, 148)
        wall(p, -66, -65, 145, 55, siding, trim)
        p.window(-53, -43, 27, 19, lit=True, lattice=True, trim=trim)
        p.window(24, -43, 37, 20, lattice=True, trim=trim)
        door(p, -10, -52, 20, 43, trim, True)
        p.roof(-75, -108, 164, 49, roof, 37 if style == 'farmhouse' else 15, thatch=style == 'farmhouse')
        p.roof(-23, -58, 50, 12, roof, 6)
        if style == 'winter':
            for x, y, w in [(-56, -111, 39), (-10, -112, 31), (26, -111, 42), (-59, -63, 20), (46, -62, 31)]:
                p.box(x, y, w, 3, SNOW[3])
                p.box(x+3, y, w-6, 1, SNOW[4])
                p.box(x+w-5, y+2, 2, 4, SNOW[2])
        else:
            flower_box(p, 35, -11, 27, RED if style == 'plaster' else GOLD)
        p.urn(-51, -5, 12, 14, TEAL)
    domestic_details(p, style)
    if style == "cedar":
        noren(p, -13, -45, 27, 10, RED)


def storefront(p, kind):
    roof, walls, trim, cloth, emblem = {
        'shop': (TEAL, SNOW, TILE, TEAL, 'shop'),
        'izakaya': (RED, WOOD, WOOD, RED, 'sake'),
        'bath': (TILE, PLASTER, WOOD, BLUE, 'bath'),
        'workshop': (TILE, PLASTER, WOOD, GOLD, 'workshop'),
        'storehouse': (TILE, PLASTER, TILE, STONE, 'storehouse'),
    }[kind]
    is_storehouse = kind == 'storehouse'
    w = 100 if is_storehouse else 128
    x = -w//2
    foundation(p, x, -1, w)
    wall(p, x, -62, w, 53, walls, trim, kind in ('izakaya', 'workshop'))
    if not is_storehouse:
        p.window(x+12, -39, 30, 22, lit=kind != 'shop', lattice=kind != 'shop', trim=trim)
        p.window(23, -39, 28, 22, lattice=kind != 'shop', trim=trim)
    else:
        p.window(-35, -44, 13, 11, lattice=True, trim=TILE)
        p.window(22, -44, 13, 11, lattice=True, trim=TILE)
        for y in range(-23, -12, 6):
            p.box(x+3, y, w-6, 1, STONE[3])
    door(p, -11, -37, 22, 27, trim, kind != 'shop')
    p.roof(x-5, -91, w+10, 30, roof, 13, 3 if kind == 'bath' else 0)
    if kind == 'shop':
        p.panel(x+2, -62, w-4, 13, TEAL)
        for u in range(x+6, -21):
            p.box(u, -52, 1, 1, GOLD[3] if u % 3 else GOLD[4])
        p.block(40, -14, 14, 12, 5, STONE, RED)
        p.box(43, -12, 8, 2, PLASTER[4])
    elif not is_storehouse:
        p.roof(-23, -55, 46, 9, roof, 4)
        noren(p, -15, -39, 30, 12, cloth)
    if kind == 'bath':
        p.panel(29, -101, 11, 26, STONE, 5)
        p.panel(27, -104, 15, 5, TILE)
    if kind == 'izakaya':
        for u in (-42, -24, 24, 42):
            p.lantern(u, -52, RED)
        p.urn(46, -4, 16, 16, GOLD)
    p.panel(-14, -61, 29, 12, PLASTER if kind == 'shop' else WOOD)
    c = TEAL[1] if kind == 'shop' else GOLD[4]
    if emblem == 'bath':
        for u in (-5, 0, 5):
            p.line([(u, -53), (u-1, -55), (u+1, -57), (u, -59)], c)
    else:
        for u, h in [(-8, 4), (-4, 6), (1, 3), (5, 5)]:
            p.line([(u, -53), (u, -53-h), (u+2, -53-h)], c)
    steps(p, -9, 24, 3)
    if kind == 'bath':
        gable(p, 0, -59, 25, 15, COPPER, CHESTNUT, True)
    if kind in ('izakaya', 'workshop'):
        vine(p, x+5, -48, 19, 13)
    if kind != 'shop':
        shrub(p, x+5, -2, 9, LILAC)
    else:
        for i in range(5):
            p.box(-54+i*5, -58, 3, 5, PLASTER[4])
        flower_box(p, -53, -4, 24)


def chapel(p):
    foundation(p, -43, -1, 86)
    wall(p, -43, -58, 86, 48, PLASTER, TILE)
    p.window(-32, -42, 12, 25, lit=True, lattice=True, trim=TILE)
    p.window(21, -42, 12, 25, lit=True, lattice=True, trim=TILE)
    door(p, -10, -40, 20, 31)
    p.roof(-50, -86, 100, 29, TILE, 14)
    wall(p, -14, -113, 28, 43, PLASTER, TILE)
    p.window(-6, -104, 12, 15, lit=True, trim=TILE)
    p.poly([(-16, -111), (0, -134), (16, -111)], TILE[0])
    p.poly([(-13, -112), (0, -132), (6, -113)], TILE[3])
    p.line([(0, -145), (0, -132)], GOLD[3], 2)
    p.line([(-5, -141), (5, -141)], GOLD[4], 2)
    p.panel(-15, -9, 30, 8, STONE)


def torii(p, ramp=RED, size=80, style='curved'):
    half = size//2
    height = size*4//5 + 5
    painted = ramp == RED
    timber = LACQUER if painted else ramp
    for sign in (-1, 1):
        x = sign*(half-12)
        p.panel(x-9, -5, 19, 6, STONE)
        p.panel(x-7, -11, 15, 8, STONE)
        column(p, x, -height, -9, 10, timber, painted, -sign*4)
        p.panel(x-sign*4-7, -height+3, 15, 6, timber)
        for i in range(3):
            plume(p, x+p.rng.randint(-8, 8), -3, 5, 3, GREEN, -1)
    p.panel(-half+1, -height+17, size-2, 7, timber)
    shade_rect(p, -half+4, -height+24, size-8, 6)
    for sign in (-1, 1):
        u = sign*(half-15)
        p.panel(u-5, -height+15, 11, 10, timber)
        p.oval(u-2, -height+18, 5, 5, GOLD[0])
        p.oval(u-1, -height+18, 3, 3, GOLD[3])
        p.box(u-1, -height+18, 1, 1, GOLD[4])
    if ramp != STONE:
        rope(p, half-17, -height+24)
    p.panel(-7, -height+3, 15, 21, timber)
    p.panel(-5, -height+5, 11, 17, GOLD)
    p.box(-4, -height+7, 9, 13, SLATE[0])
    for v in (-height+10, -height+16):
        p.oval(-2, v-2, 5, 5, GOLD[2])
        p.box(-1, v-1, 3, 3, GOLD[4])
        p.box(0, v, 1, 1, timber[0])
    cap = SLATE if painted else ramp
    for u in range(-half-4, half+5):
        rise = round(9*(abs(u)/(half+4))**4) if style == 'curved' else 0
        y = -height-rise
        for v, light in enumerate((6, 32, 27, 22, 14, 5, 8, 30, 24, 20, 12, 5)):
            material = cap if v < 6 else timber
            p.box(u, y+v-6, 1, 1, tone(material, light+p.rng.uniform(-2, 2)-u/16))
        if painted:
            p.box(u, y-1, 1, 1, GOLD[3 if abs(u) > half-3 else 1])
    if ramp == STONE:
        vine(p, -half+3, -height-5, 21, 16)
        vine(p, half-12, -height+17, 9, 10)
    if ramp == WOOD:
        for u in (-11, 11):
            p.lantern(u, -height+27, GOLD, 6)


def shrine(p, small=False):
    half = 23 if small else 56
    top = -50 if small else -72
    base = -12 if small else -19
    foundation(p, -half, -1, half*2)
    wall(p, -half+2, top, half*2-4, base-top+3, CHESTNUT, LACQUER, True)
    if not small:
        for u in (-46, 23):
            p.window(u, -57, 23, 30, True, True, CHESTNUT)
        for u in (-50, -21, 21, 50):
            column(p, u, -70, -16, 7, LACQUER, True)
    for u in (-13, 0):
        p.panel(u, top+6, 14, base-top-4, LACQUER, 4)
        p.window(u+2, top+11, 9, 12 if small else 19, True, True, CHESTNUT)
        p.panel(u+2, base-9, 10, 9, CHESTNUT)
        p.oval(u+(9 if u < 0 else 1), base-12, 4, 4, GOLD[3])
    veranda(p, -half-2, base, half*2+4)
    if not small:
        for u in (-56, 21):
            railing(p, u, -14, 34, LACQUER)
    brackets(p, -half+1, top+2, 2*half-2, LACQUER, True)
    roof_height = 28 if small else 48
    ridge = top-roof_height
    p.roof(-half-10, ridge, 2*half+20, roof_height, COPPER, 12 if small else 21, 5)
    # Crossed finials and paired metal ridge caps.
    for sign in (-1, 1):
        u = sign*(half-(5 if small else 13))
        for slope in (-1, 1):
            end = (u+slope*8, ridge-17)
            p.line([(u-slope*4, ridge), end], CHESTNUT[0], 4)
            p.line([(u-slope*4, ridge), end], GOLD[2], 2)
            p.box(end[0]-1, end[1], 3, 3, GOLD[4])
    for u in range(-half+19, half-15, 10):
        p.panel(u, ridge-9, 5, 9, CHESTNUT)
        p.box(u+1, ridge-8, 3, 2, GOLD[4])
    if not small:
        gable(p, 0, -64, 35, 23, SLATE, LACQUER, True)
        for u in (-28, 28):
            column(p, u, -60, -16, 6, LACQUER, True)
            p.lantern(u+(-8 if u < 0 else 8), -52, GOLD, 10)
    else:
        for u in (-17, 17):
            column(p, u, -45, -11, 5, LACQUER, True)
    rope(p, 15 if small else 25, top+13)
    if not small:
        for v in range(-55, -22):
            p.box(-1, v, 3, 1, GOLD[1+v%3])
        p.oval(-3, -56, 7, 7, GOLD[3])
        p.box(-2, -24, 5, 6, RED[2])
        p.box(-1, -23, 2, 4, GOLD[3])
    steps(p, -10 if small else -15, 17 if small else 30, 4 if small else 5)
    for u in (-half, half):
        shrub(p, u, 0, 6 if small else 10, LILAC)
