"""Playable room art. Positions, surface heights and footprints are in native pixels."""
from math import sin

from architecture import CHESTNUT, shrub
from joinery import shade_rect, tone
from locale_pixels import GOLD, PLASTER, RED, SNOW, STONE, TEAL, WOOD, Pixels


def boards(p, x, y, width, height, pitch, ramp):
    for v in range(height):
        for u in range(width):
            row, offset = divmod(v, pitch)
            level = 28 + 3*sin(row*14) + 2*sin(.25*u+v*2) + p.rng.uniform(-1.6, 1.6)
            if not offset or (u+row*17)%48 == 0:
                level -= 10
            elif offset == 1:
                level += 4
            p.box(x+u, y+v, 1, 1, tone(ramp, level))


def bedding(futon=False):
    height = 32 if futon else 48
    p = Pixels((32, height), (0, 0), 237)
    p.panel(0, 0, 32, height, PLASTER if futon else CHESTNUT)
    p.panel(2, 2, 28, height-5, SNOW)
    p.panel(5, 3, 22, 8 if futon else 12, PLASTER)
    p.box(7, 4, 18, 4 if futon else 7, '#fff2d3')
    y = 10 if futon else 15
    ramp = RED if futon else TEAL
    for v in range(y, height-3):
        for u in range(2, 30):
            light = 27+3*sin(u*.78+v*.09)-max(0, abs(u-16)-10)*3
            if v > height-8:
                light -= 3*(v-height+8)
            p.box(u, v, 1, 1, tone(ramp, light))
    for u in (6, 15, 24):
        for v in range(y+8, height-6, 9):
            p.box(u-2, v, 5, 1, ramp[4])
            p.box(u, v-2, 1, 5, ramp[4])
            p.box(u, v, 1, 1, GOLD[4])
    p.panel(1, y, 30, 5, PLASTER if futon else TEAL)
    return p.image


def build_room(out):
    p = Pixels((160, 128), (0, 0), 31)
    boards(p, 0, 0, 160, 128, 8, WOOD)
    for x in (0, 150):
        p.panel(x, 0, 10, 128, CHESTNUT)
    for x, width in [(0, 64), (80, 80)]:
        p.panel(x, 121, width, 7, CHESTNUT)
    p.panel(0, 0, 160, 16, PLASTER)
    for x in (10, 39, 91, 146):
        p.panel(x, 0, 5, 16, CHESTNUT)
    for x in (49, 106):
        p.window(x, 2, 34, 11, False, True, CHESTNUT)
    shade_rect(p, 10, 16, 140, 11, .6)
    p.panel(45, 56, 55, 42, GOLD)
    p.panel(47, 58, 51, 38, RED)
    for u in range(50, 97):
        for v in range(61, 93):
            level = 22+2*((u+v)%2)+3*sin(u*.22+v*.14)
            if (abs(u-73)+abs(v-77))%12 == 0:
                level += 5
            p.box(u, v, 1, 1, tone(RED, level))
    for u in range(50, 98, 5):
        p.box(u, 59, 2, 1, GOLD[4])
        p.box(u, 94, 2, 1, GOLD[4])
    p.panel(63, 118, 18, 8, GOLD, 3)
    p.image.save(out/'inside.png')
    bedding().save(out/'bed.png')
    p = Pixels((32, 32), (0, 0), 23)
    for x in (2, 25):
        p.panel(x, 23, 5, 9, CHESTNUT)
    p.panel(0, 0, 32, 28, CHESTNUT)
    boards(p, 1, 1, 30, 23, 8, WOOD)
    p.box(1, 24, 30, 1, WOOD[4])
    p.image.save(out/'table.png')
    p = Pixels((16, 16), (0, 0))
    p.panel(0, 0, 16, 16, CHESTNUT, 8)
    p.panel(0, 0, 16, 13, SNOW)
    p.panel(2, 2, 12, 9, STONE)
    p.box(4, 5, 8, 4, TEAL[2])
    p.box(5, 8, 4, 1, TEAL[4])
    p.box(7, 0, 3, 7, STONE[1])
    p.box(7, 1, 2, 5, SNOW[4])
    p.image.save(out/'sink.png')
    p = Pixels((16, 20), (8, 19), 18)
    p.urn(0, 0, 12, 10, RED)
    shrub(p, 0, -8, 7)
    p.image.save(out/'pot.png')
