"""South-facing cedar furniture for Engawa's 16 px tile grid (Pillow only).

Rebuild with: python -B art/source/functional_furniture.py
"""

from pathlib import Path

from locale_pixels import GOLD, TEAL, WOOD, Pixels


OUT = Path(__file__).resolve().parents[2] / 'src/Game/assets/original/seaside'

# The room's WOOD ramp, with warmer exposed edges and cooler joinery shadows.
EDGE = '#352732'
RECESS = WOOD[0]
END_GRAIN = WOOD[1]
CEDAR_SHADE = '#a26347'
CEDAR_FACE = '#c18455'
CEDAR_LIGHT = WOOD[3]
CEDAR_TOP = '#e6ae73'
BEVEL = WOOD[4]
SUN = '#f9d49a'
IRON = '#463640'


def cedar_slab(p, width, y, depth, grain):
    """Lay an uninterrupted top above a shaded south-facing apron."""
    front = y + depth
    last = width - 1
    p.poly([(3, y), (last-3, y), (last, y+3), (last, front+2),
            (last-1, front+3), (1, front+3), (0, front+2), (0, y+3)], EDGE)
    p.poly([(3, y+1), (last-3, y+1), (last-1, y+3), (last-1, front-1),
            (1, front-1), (1, y+3)], CEDAR_TOP)
    p.line([(2, y+3), (4, y+1), (width//2, y+1)], SUN)
    p.box(width//2+1, y+1, width//2-5, 1, BEVEL)
    for x, row, length, color in grain:
        p.box(x, y+row, length, 1, color)
    p.box(1, front, width-2, 1, BEVEL)
    p.box(2, front+1, width-4, 1, CEDAR_FACE)
    p.box(2, front+2, width-4, 1, CEDAR_SHADE)
    p.box(last-4, front+2, 3, 1, END_GRAIN)


def leg(p, x, y, bottom, light):
    p.box(x, y, 4, bottom-y+1, EDGE)
    p.box(x+1, y, 2, bottom-y, CEDAR_SHADE if light else END_GRAIN)
    p.box(x+1, y+1, 1, max(1, bottom-y-2), CEDAR_LIGHT if light else CEDAR_FACE)


def chair():
    p = Pixels((16, 24), (0, 0))
    p.shadow(1, 19, 14, 5)
    # The steam-bent back sits behind the open seat; light shows through the slats.
    p.poly([(2, 4), (3, 2), (5, 1), (10, 1), (12, 2), (13, 4),
            (13, 13), (11, 13), (10, 6), (5, 6), (4, 13), (2, 13)], EDGE)
    p.poly([(3, 4), (5, 2), (10, 2), (12, 4), (12, 5), (3, 5)], CEDAR_FACE)
    p.line([(3, 4), (5, 2), (9, 2)], BEVEL)
    p.box(4, 4, 7, 1, CEDAR_TOP)
    p.box(3, 6, 1, 7, CEDAR_LIGHT)
    p.box(12, 6, 1, 7, CEDAR_SHADE)
    p.box(6, 6, 1, 6, END_GRAIN)
    p.box(9, 6, 1, 6, CEDAR_SHADE)
    p.box(5, 19, 6, 2, RECESS)
    leg(p, 1, 16, 23, True)
    leg(p, 11, 16, 23, False)
    cedar_slab(p, 16, 10, 6, [(4, 3, 7, BEVEL), (3, 5, 5, CEDAR_LIGHT),
                               (9, 5, 4, CEDAR_LIGHT)])
    return p.image


def bench():
    p = Pixels((32, 24), (0, 0))
    p.shadow(1, 19, 30, 5)
    # Low backless genkan bench with a pegged stretcher and two clear places to sit.
    p.box(5, 19, 22, 3, RECESS)
    p.box(6, 19, 20, 1, CEDAR_SHADE)
    p.box(7, 20, 18, 1, END_GRAIN)
    leg(p, 2, 15, 23, True)
    leg(p, 26, 15, 23, False)
    cedar_slab(p, 32, 9, 7, [(5, 3, 10, BEVEL), (19, 3, 8, BEVEL),
                              (3, 5, 9, CEDAR_LIGHT), (13, 5, 6, CEDAR_LIGHT),
                              (21, 5, 8, CEDAR_LIGHT), (24, 4, 4, CEDAR_LIGHT)])
    p.box(3, 18, 1, 1, BEVEL)
    p.box(27, 18, 1, 1, CEDAR_TOP)
    return p.image


def counter():
    p = Pixels((32, 24), (0, 0))
    p.shadow(0, 19, 32, 5)
    leg(p, 2, 19, 23, True)
    leg(p, 26, 19, 23, False)
    p.box(1, 9, 30, 13, EDGE)
    p.box(2, 10, 28, 11, CEDAR_FACE)
    p.box(3, 12, 11, 8, RECESS)
    p.box(4, 13, 9, 6, CEDAR_LIGHT)
    p.box(4, 13, 9, 1, BEVEL)
    p.box(6, 14, 1, 5, CEDAR_TOP)
    p.box(10, 15, 2, 1, IRON)
    p.box(16, 12, 13, 8, RECESS)
    p.box(17, 15, 11, 3, END_GRAIN)
    p.box(17, 18, 11, 1, CEDAR_SHADE)
    p.box(2, 20, 28, 1, END_GRAIN)
    cedar_slab(p, 32, 1, 8, [(5, 3, 11, BEVEL), (19, 4, 7, BEVEL),
                              (3, 6, 13, CEDAR_LIGHT), (17, 6, 12, CEDAR_LIGHT),
                              (24, 5, 4, CEDAR_LIGHT)])
    return p.image


def cupboard():
    p = Pixels((16, 32), (0, 0))
    p.shadow(0, 27, 16, 5)
    leg(p, 1, 26, 31, True)
    leg(p, 11, 26, 31, False)
    p.box(1, 5, 14, 24, EDGE)
    p.box(2, 6, 12, 22, CEDAR_FACE)
    p.box(2, 11, 1, 16, CEDAR_LIGHT)
    p.box(13, 10, 1, 18, END_GRAIN)
    # Sea-glass door over a single linen drawer, as on a small kitchen cabinet.
    p.box(3, 10, 10, 13, RECESS)
    p.box(4, 11, 8, 11, CEDAR_LIGHT)
    p.box(5, 12, 6, 8, TEAL[0])
    p.box(6, 13, 4, 6, TEAL[2])
    p.box(6, 13, 1, 4, TEAL[3])
    p.box(6, 13, 2, 1, TEAL[4])
    p.box(6, 16, 4, 1, TEAL[1])
    p.box(9, 18, 1, 1, TEAL[3])
    p.box(10, 21, 2, 1, IRON)
    p.box(3, 24, 10, 3, RECESS)
    p.box(4, 24, 8, 2, CEDAR_LIGHT)
    p.box(7, 25, 2, 1, IRON)
    cedar_slab(p, 16, 2, 4, [(4, 3, 8, CEDAR_LIGHT)])
    return p.image


def wardrobe():
    p = Pixels((32, 40), (0, 0))
    p.shadow(0, 35, 32, 5)
    leg(p, 2, 35, 39, True)
    leg(p, 26, 35, 39, False)
    p.box(1, 4, 30, 33, EDGE)
    p.box(2, 5, 28, 31, CEDAR_SHADE)
    p.box(2, 9, 1, 26, CEDAR_LIGHT)
    p.box(29, 8, 1, 27, END_GRAIN)
    # Tall bookmatched door panels, with a round brass pull on either stile.
    p.box(3, 8, 26, 26, RECESS)
    for x, face, lighter in [(4, CEDAR_FACE, CEDAR_LIGHT), (17, CEDAR_SHADE, CEDAR_FACE)]:
        p.box(x, 9, 11, 24, face)
        p.box(x, 9, 11, 1, lighter)
        p.box(x+2, 11, 7, 20, END_GRAIN)
        p.box(x+3, 12, 5, 18, lighter)
        p.box(x+7, 13, 1, 16, face)
        p.box(x+4, 14, 1, 6, face)
        p.line([(x+4, 20), (x+5, 21), (x+5, 24), (x+4, 25), (x+4, 27)], face)
        p.box(x+3, 30, 5, 1, face)
    for x in (13, 17):
        p.box(x, 20, 2, 3, IRON)
        p.box(x, 20, 1, 1, GOLD[3])
        p.box(x+1, 21, 1, 1, GOLD[2])
    p.box(1, 34, 30, 3, EDGE)
    p.box(2, 34, 28, 1, CEDAR_LIGHT)
    p.box(2, 35, 28, 1, CEDAR_SHADE)
    cedar_slab(p, 32, 0, 5, [(5, 3, 11, BEVEL), (20, 3, 8, CEDAR_LIGHT)])
    return p.image


if __name__ == '__main__':
    for render in (chair, bench, counter, cupboard, wardrobe):
        render().save(OUT / f'{render.__name__}.png')
