"""Draw Engawa's three alternate furniture elevations at native resolution.

Run with: python -B art/source/directional_furniture.py [--preview path.png]
The south sprites and fountain are read-only reference art.
"""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw

from functional_furniture import (BEVEL, CEDAR_FACE, CEDAR_LIGHT, CEDAR_SHADE,
                                  CEDAR_TOP, EDGE, END_GRAIN, IRON, RECESS, SUN,
                                  cedar_slab, leg)
from locale_pixels import GOLD, TEAL, Pixels


SEASIDE = Path(__file__).resolve().parents[2] / 'src/Game/assets/original/seaside'
OUT = SEASIDE / 'directional'
TILE = 16
# Width, depth, native south height. A side view may need a longer canvas.
METRICS = {
    'bed': (2, 3, 48), 'futon': (2, 2, 32), 'bench': (2, 1, 24),
    'chair': (1, 1, 24), 'counter': (2, 1, 24), 'cupboard': (1, 1, 32),
    'partition': (1, 1, 32), 'wardrobe': (2, 1, 40), 'table': (2, 2, 32),
    'kitchen_sink': (1, 1, 16), 'pot': (1, 1, 20),
}
LINEN = ('#816960', '#b59a80', '#d4ba94', '#ead6ad', '#fff2d3')
MATTRESS = ('#221826', '#3b475e', '#667792', '#8ca5b9', '#c2d5d9')
SEA_QUILT = ('#233840', '#356062', '#4c7b79', '#689992', '#aed2b4')
RED_QUILT = ('#492936', '#85393c', '#bc5142', '#db7052', '#f39b62')


def south_path(kind):
    return SEASIDE / ('sink.png' if kind == 'kitchen_sink' else f'{kind}.png')


def native_size(kind, facing):
    width, depth, height = METRICS[kind]
    if facing % 2:
        width, depth = depth, width
    return width * TILE, max(height, depth * TILE)


def grain(p, x, y, w, h, colors, *, along_depth=False, density=12):
    """Draw short staggered flecks within the surface, never over its bevel."""
    run, cross = (h, w) if along_depth else (w, h)
    for _ in range(w * h // density):
        u, v = p.rng.randrange(run), p.rng.randrange(cross)
        length = min(run - u, p.rng.randrange(2, 7))
        color = p.rng.choice(colors)
        if along_depth:
            p.box(x + v, y + u, 1, length, color)
        else:
            p.box(x + u, y + v, length, 1, color)


def cedar_top(p, w, y, depth, along_depth=False):
    cedar_slab(p, w, y, depth, [])
    grain(p, 3, y + 2, w - 6, depth - 3, (BEVEL, CEDAR_LIGHT, '#dda670'),
          along_depth=along_depth, density=8)
    if along_depth:
        p.box(w // 2, y + 3, 1, depth - 4, '#d19966')
        grain(p, w // 2 + 1, y + 3, 1, depth - 4, (BEVEL, CEDAR_TOP), along_depth=True)


def post(p, x, y, bottom, light):
    leg(p, x, y, bottom, light)
    p.box(x + 1, bottom - 2, 1, 1, CEDAR_FACE if light else CEDAR_SHADE)


def panel(p, x, y, w, h, lit=True):
    p.box(x, y, w, h, RECESS)
    p.box(x + 1, y + 1, w - 2, h - 2, CEDAR_FACE if lit else CEDAR_SHADE)
    p.box(x + 1, y + 1, w - 2, 1, CEDAR_LIGHT if lit else CEDAR_FACE)
    p.box(x + 1, y + 2, 1, h - 4, CEDAR_LIGHT if lit else CEDAR_FACE)
    grain(p, x + 2, y + 2, w - 4, h - 4,
          (CEDAR_SHADE, '#b47551', '#c98b5b') if lit else (END_GRAIN, '#ad6f4d'),
          along_depth=True, density=9)


def side(p, west, w, x, y, width, height, color):
    """Place a detail on the visible left or right edge, with fixed scene lighting."""
    p.box(x if west else w - x - width, y, width, height, color)


def pillow(p, x, y, w, h):
    p.poly([(x + 2, y), (x + w - 3, y), (x + w - 1, y + 2),
            (x + w - 1, y + h - 3), (x + w - 3, y + h - 1),
            (x + 2, y + h - 1), (x, y + h - 3), (x, y + 2)], LINEN[1])
    p.box(x + 1, y + 2, w - 2, h - 4, LINEN[3])
    p.box(x + 2, y + 1, w - 4, h - 4, LINEN[4])
    p.box(x + 2, y + h - 3, w - 4, 1, LINEN[2])
    p.box(x + w - 2, y + 3, 1, h - 5, LINEN[2])


def quilt(p, x, y, w, h, ramp, turned):
    p.poly([(x + 2, y), (x + w - 2, y), (x + w - 1, y + 2),
            (x + w - 1, y + h - 3), (x + w - 3, y + h - 1),
            (x + 1, y + h - 1), (x, y + h - 3), (x, y + 2)], ramp[0])
    for row in range(2, h - 2):
        for col in range(1, w - 1):
            u, v = (row, col) if turned else (col, row)
            fold = (u + v // 4) % 7
            tone = 3 if fold in (1, 2) else 2
            if fold in (0, 6) or row >= h - 4 or col >= w - 3:
                tone -= 1
            p.box(x + col, y + row, 1, 1, ramp[max(1, tone)])
    p.box(x + 2, y + 1, w - 4, 1, ramp[3])
    stitches = '#f8bb7e' if ramp == RED_QUILT else '#9fc7ad'
    stitch_center = LINEN[3] if ramp == RED_QUILT else ramp[4]
    for row in range(5, h - 4, 8):
        for col in range(5, w - 4, 9):
            p.box(x + col - 2, y + row, 5, 1, stitches)
            p.box(x + col, y + row - 2, 1, 5, stitches)
            p.box(x + col, y + row, 1, 1, stitch_center)


def bedding(p, w, h, facing, futon=False):
    turned = facing % 2
    west = facing == 1
    frame = MATTRESS[0] if not futon else '#514046'
    edge = '#905742' if not futon else LINEN[1]
    p.box(1, 1, w - 2, h - 1, frame)
    p.box(2, 2, w - 4, h - 3, edge)
    p.box(3, 3, w - 6, h - 5, MATTRESS[1])
    p.box(4, 4, w - 8, h - 7, MATTRESS[2])
    p.box(4, 4, w - 8, 1, MATTRESS[4])
    p.box(4, h - 4, w - 8, 1, MATTRESS[3])
    p.box(3, 6, 1, h - 11, '#c68d60' if not futon else LINEN[2])
    ramp = RED_QUILT if futon else SEA_QUILT
    if turned:
        pillow_x = w - 13 if west else 4
        quilt_x = 4 if west else 13
        pillow(p, pillow_x, 7, 9, h - 15)
        quilt(p, quilt_x, 5, w - 17, h - 10, ramp, True)
        binding_x = w - 15 if west else 13
        p.box(binding_x, 6, 2, h - 12, ramp[3])
        for y in range(8, h - 6, 4):
            p.box(binding_x, y, 1, 1, ramp[4])
        if not futon:
            side(p, not west, w, 1, 1, 3, h - 4, '#592e33')
            side(p, not west, w, 1, 2, 1, h - 6, '#b67b53')
    else:
        quilt(p, 4, 5, w - 8, h - 20, ramp, False)
        pillow(p, 7, h - 16, w - 14, 9)
        p.box(5, h - 17, w - 10, 1, ramp[4])
        if not futon:
            p.box(1, h - 6, w - 2, 5, '#44252e')
            p.box(2, h - 6, w - 4, 1, '#b67b53')
            grain(p, 3, h - 5, w - 6, 2, ('#6d3e35', '#905742'))
    p.box(2, h - 2, w - 4, 1, edge)
    if not futon:
        p.box(2, h - 1, 3, 1, frame)
        p.box(w - 5, h - 1, 3, 1, frame)


def seating(p, w, h, facing, chair=False):
    west, turned = facing == 1, facing % 2
    top = 10 if chair else (6 if turned else 9)
    depth = 6 if chair else (17 if turned else 7)
    apron = top + depth
    if chair and turned:
        # A raked profile behind the seat leaves the space under the top rail open.
        x = 11 if west else 3
        lean = 1 if west else -1
        p.line([(x + lean, 2), (x, 8), (x - lean, 13)], EDGE, 3)
        p.line([(x + lean, 3), (x, 8), (x - lean, 12)], CEDAR_FACE)
        side(p, not west, w, 2, 2, 5, 3, EDGE)
        side(p, not west, w, 3, 2, 3, 1, CEDAR_LIGHT)
        side(p, not west, w, 3, 4, 4, 1, CEDAR_SHADE)
        side(p, not west, w, 5, 5, 2, 7, END_GRAIN)
        side(p, not west, w, 6, 6, 1, 5, CEDAR_FACE)
    elif chair:
        p.poly([(2, 4), (4, 1), (11, 1), (13, 4), (13, 12), (2, 12)], EDGE)
        p.box(4, 2, 8, 3, CEDAR_FACE)
        p.box(5, 2, 5, 1, BEVEL)
        for x in (4, 7, 10):
            p.box(x, 5, 2, 6, CEDAR_SHADE)
        for x in (6, 9):
            p.box(x, 5, 1, 6, (0, 0, 0, 0))
    if turned and not chair:
        post(p, 2, top + 5, top + 12, False)
        post(p, w - 6, top + 5, top + 12, False)
    p.box(4, h - 5, w - 8, 2, RECESS)
    p.box(5, h - 5, w - 10, 1, CEDAR_SHADE)
    post(p, 1 if chair else 2, apron, h - 1, True)
    post(p, w - (5 if chair else 6), apron, h - 1, False)
    cedar_top(p, w, top, depth, turned and not chair)
    p.box(3, h - 5, 1, 1, BEVEL)
    p.box(w - 5, h - 5, 1, 1, CEDAR_FACE)


def counter(p, w, h, facing):
    turned, west = facing % 2, facing == 1
    depth = 17 if turned else 8
    apron = depth + 1
    post(p, 2, h - 6, h - 1, True)
    post(p, w - 6, h - 6, h - 1, False)
    p.box(1, apron, w - 2, h - apron - 2, EDGE)
    p.box(2, apron + 1, w - 4, h - apron - 4, CEDAR_FACE)
    if turned:
        panel(p, 3, apron + 3, w - 6, h - apron - 6, west)
        side(p, west, w, 1, apron + 2, 2, h - apron - 5, CEDAR_LIGHT if west else END_GRAIN)
        side(p, west, w, 2, apron + 5, 2, 1, IRON)
    else:
        panel(p, 3, apron + 2, 12, h - apron - 5)
        panel(p, 15, apron + 2, 14, h - apron - 5, False)
        p.box(14, apron + 3, 2, h - apron - 7, RECESS)
        p.box(3, h - 6, w - 6, 1, CEDAR_SHADE)
    cedar_top(p, w, 1, depth, turned)


def table(p, w, h, facing):
    # The table shares the original's broad, low, pegged plank construction.
    p.box(3, 25, w - 6, 2, RECESS)
    post(p, 2, 24, h - 1, True)
    post(p, w - 6, 24, h - 1, False)
    p.box(0, 0, w, 27, '#221826')
    p.box(1, 1, w - 2, 23, '#ca8e5e')
    p.box(1, 1, w - 3, 1, '#dca46d')
    p.box(1, 2, 1, 21, '#d89e68')
    p.box(w - 2, 2, 1, 22, '#b07755')
    p.box(1, 24, w - 2, 1, '#915e4c')
    p.box(2, 25, w - 4, 1, '#5e3d3e')
    grain(p, 2, 2, w - 4, 21, ('#b77d57', '#c3895c', '#d09461', '#d69a63', '#dca46d'),
          along_depth=bool(facing % 2), density=4)
    if facing % 2:
        for x in (9, 22):
            p.box(x, 3, 1, 19, '#a77352')
            p.box(x + 1, 4, 1, 17, '#dca46d')
        x, y = (11, 12) if facing == 1 else (17, 7)
        p.box(x, y, 1, 8, '#a77352')
    else:
        for y in (8, 16):
            p.box(1, y, w - 2, 1, '#a77352')
            p.box(2, y + 1, w - 4, 1, '#dca46d')
        p.box(15, 2, 1, 6, '#a77352')
    p.box(3, 26, 1, 1, CEDAR_TOP)
    p.box(w - 5, 26, 1, 1, CEDAR_FACE)


def cabinet(p, w, h, facing, wardrobe=False):
    turned, west = facing % 2, facing == 1
    post(p, 1, h - 6, h - 1, True)
    post(p, w - 5, h - 6, h - 1, False)
    p.box(1, 3, w - 2, h - 6, EDGE)
    p.box(2, 4, w - 4, h - 8, CEDAR_FACE)
    if turned:
        panel(p, 3, 9, w - 6, h - 15, west)
        side(p, west, w, 2, 8, 2, h - 13, CEDAR_LIGHT if west else END_GRAIN)
        for y in (11, h - 10):
            side(p, west, w, 2, y, 2, 3, IRON)
            side(p, west, w, 2, y, 1, 1, GOLD[2])
        if not wardrobe:
            side(p, west, w, 4, 13, 1, 8, TEAL[1])
            side(p, west, w, 4, 13, 1, 2, TEAL[3])
    else:
        for x in range(3, w - 3, 7 if wardrobe else 5):
            width = min(8 if wardrobe else 6, w - x - 2)
            if width >= 4:
                panel(p, x, 8, width, h - 14, x % 2 != 0)
        p.box(3, h - 12, w - 6, 2, END_GRAIN)
        p.box(4, h - 12, w - 8, 1, CEDAR_SHADE)
        for x in (4, w - 5):
            p.box(x, h - 11, 1, 1, IRON)
    p.box(2, h - 5, w - 4, 1, CEDAR_LIGHT)
    p.box(2, h - 4, w - 4, 1, END_GRAIN)
    cedar_top(p, w, 1 if wardrobe else 2, 5 if turned else 4, bool(turned))


def partition(p, w, h, facing):
    frame, trim, paper = '#473137', '#d09461', '#ebd8b1'
    if facing % 2:
        # A return recedes down the tile, exposing the frame's thickness.
        west = facing == 1
        edge_x = 4 if west else 9
        inner_x = 10 if west else 4
        fall = 4
        p.poly([(edge_x, 0), (inner_x, fall), (inner_x, h - 2),
                (edge_x, h - 1)], frame)
        for i in range(1, 6):
            x = edge_x + i if west else edge_x - i
            y = i * fall // 6
            p.box(x, y + 2, 1, 19, paper if i < 4 else '#d8bc99')
            p.box(x, y + 21, 1, 6 - y, trim if i < 4 else '#a46c50')
            for rung in (6, 12, 18):
                p.box(x, y + rung, 1, 1, '#bd835a')
            p.box(x, y + 1, 1, 1, '#e2ae76')
        p.box(edge_x, 1, 1, h - 2, trim if west else '#a46c50')
        p.box(inner_x, fall + 2, 1, h - fall - 4, '#845548' if west else trim)
        p.box(min(edge_x, inner_x) - 1, h - 2, 9, 2, frame)
        p.box(min(edge_x, inner_x), h - 2, 7, 1, trim)
    else:
        p.box(0, 0, w, h, frame)
        p.box(1, 1, w - 2, h - 2, trim)
        p.box(2, 3, w - 4, 16, '#d8bc99')
        p.box(3, 3, w - 6, 15, paper)
        for x in (5, 10):
            p.box(x, 3, 1, 16, '#ba8359')
            p.box(x + 1, 4, 1, 14, '#e2cda8')
        for y in (7, 12, 18):
            p.box(2, y, w - 4, 1, '#b6835e')
        p.box(1, 20, w - 2, 2, '#845548')
        for x in (2, 7, 11):
            panel(p, x, 22, 4, 7, x != 11)
        p.box(0, h - 3, w, 1, '#e2ae76')
        p.box(0, h - 2, w, 1, '#845548')


def sink(p, w, h, facing):
    steel = ('#323442', '#3b475e', '#667792', '#8b9fb5', '#eaece1')
    post(p, 2, 11, h - 1, True)
    post(p, w - 6, 11, h - 1, False)
    p.box(1, 9, w - 2, 6, '#402129')
    p.box(2, 11, w - 4, 3, '#874833')
    p.box(3, 12, w - 6, 1, '#a06b49')
    p.poly([(2, 2), (13, 2), (15, 4), (15, 10), (13, 12),
            (2, 12), (0, 10), (0, 4)], steel[0])
    p.box(2, 3, 12, 8, steel[2])
    p.box(3, 4, 10, 6, steel[0])
    p.box(4, 5, 8, 4, TEAL[1])
    p.box(5, 6, 6, 2, TEAL[2])
    p.box(5, 8, 4, 1, TEAL[4])
    p.box(3, 3, 10, 1, steel[4])
    p.box(2, 4, 1, 5, steel[3])
    p.box(3, 10, 10, 1, steel[3])
    if facing % 2:
        west = facing == 1
        side(p, not west, w, 0, 4, 2, 5, steel[4] if not west else steel[3])
        side(p, not west, w, 0, 5, 5, 2, steel[4])
        side(p, not west, w, 3, 6, 2, 1, '#c4c1b2')
    else:
        p.box(7, 6, 2, 5, steel[0])
        p.box(7, 6, 1, 4, steel[4])
        p.box(7, 5, 3, 1, steel[4])
        p.box(2, 10, 12, 1, steel[2])


def plant(p, w, h, facing):
    # Original terracotta and green foliage, with different stems and flowers
    # visible around the pot rather than a flat reflection of one side.
    p.poly([(2, 12), (13, 12), (13, 15), (11, 18), (9, 19),
            (5, 19), (3, 17)], '#492936')
    p.poly([(3, 13), (12, 13), (12, 16), (10, 18), (5, 18),
            (4, 17)], '#ae493e')
    p.box(3, 13, 10, 2, '#c65944')
    p.box(4, 14, 2, 3, '#e67954')
    p.box(6, 16, 3, 1, '#c65944')
    p.box(9, 17, 2, 1, '#823851')
    p.box(4, 12, 9, 1, '#5a3038')
    clusters = {
        1: [(5, 3, 3, 2), (10, 5, 4, 3), (4, 8, 4, 3), (9, 9, 4, 4), (12, 9, 2, 2)],
        2: [(7, 3, 4, 2), (11, 6, 4, 3), (4, 6, 4, 3), (6, 10, 4, 3), (11, 10, 3, 2)],
        3: [(9, 3, 4, 2), (4, 5, 3, 3), (11, 7, 4, 3), (5, 9, 4, 3), (9, 11, 3, 2)],
    }
    greens = ('#172e32', '#1e4039', '#275441', '#386947', '#50834c', '#6c9a4d', '#8bb355')
    for x, y, rx, ry in clusters[facing]:
        p.oval(x - rx, y - ry, rx * 2 + 1, ry * 2 + 1, greens[0])
        for i in range(rx * ry):
            u, v = p.rng.randint(-rx + 1, rx - 1), p.rng.randint(-ry + 1, ry - 1)
            if (u / rx) ** 2 + (v / ry) ** 2 < 0.9:
                tone = max(1, min(6, int(3 - u * 0.45 - v * 0.65) + p.rng.randrange(-1, 2)))
                p.box(x + u, y + v, min(2, rx - u), 1, greens[tone])
    flowers = {1: [(3, 5), (9, 2), (11, 7)], 2: [(5, 3), (10, 4)],
               3: [(8, 2), (3, 6), (13, 5)]}
    for x, y in flowers[facing]:
        p.box(x, y, 2, 3, '#823851')
        p.box(x - 1, y + 1, 4, 1, '#d85e81')
        p.box(x, y, 2, 2, '#f68e9c')
        p.box(x, y, 1, 1, '#ffd6bf')


RENDERERS = {
    'bed': bedding, 'futon': lambda p, w, h, f: bedding(p, w, h, f, futon=True),
    'bench': seating, 'chair': lambda p, w, h, f: seating(p, w, h, f, chair=True),
    'counter': counter, 'cupboard': cabinet, 'partition': partition,
    'wardrobe': lambda p, w, h, f: cabinet(p, w, h, f, wardrobe=True),
    'table': table, 'kitchen_sink': sink, 'pot': plant,
}


def generate():
    OUT.mkdir(parents=True, exist_ok=True)
    for index, kind in enumerate(METRICS):
        for facing in (1, 2, 3):
            w, h = native_size(kind, facing)
            p = Pixels((w, h), (0, 0), seed=index * 11 + facing)
            if kind not in ('bed', 'futon', 'partition'):
                p.shadow(0, h - 5, w, 5)
            RENDERERS[kind](p, w, h, facing)
            p.image.save(OUT / f'{kind}_{facing}.png')


def verify():
    assert not list(OUT.glob('*_0.png')), 'South duplicates are unused.'
    for kind in METRICS:
        with Image.open(south_path(kind)) as south:
            assert south.size == native_size(kind, 0), (kind, south.size)
        for facing in (1, 2, 3):
            path = OUT / f'{kind}_{facing}.png'
            with Image.open(path) as image:
                assert image.mode == 'RGBA' and image.size == native_size(kind, facing), path
                opaque = image.getchannel('A').point(lambda value: 255 if value == 255 else 0).getbbox()
                assert opaque and opaque[3] == image.height, (path, opaque)
    print(f'Verified {len(METRICS) * 3} alternate views at native size.')


def preview(path):
    zoom, row_gap, margin, label_w, column_w = 3, 7, 8, 89, 48 * 3 + 8
    header = 23
    rows = [(kind, max(native_size(kind, f)[1] for f in range(4)) * zoom + row_gap)
            for kind in METRICS]
    sheet = Image.new('RGB', (margin * 2 + label_w + column_w * 4,
                              header + sum(height for _, height in rows) + margin), '#242934')
    draw = ImageDraw.Draw(sheet)
    for facing, label in enumerate(('South (original)', 'West', 'North', 'East')):
        draw.text((margin + label_w + facing * column_w + column_w // 2, margin),
                  label, fill='#f1e4c8', anchor='mt')
    y = header
    for index, (kind, height) in enumerate(rows):
        if index % 2 == 0:
            draw.rectangle((margin, y, sheet.width - margin - 1, y + height - 1), fill='#2e3540')
        draw.text((margin + 5, y + height // 2), kind.replace('_', ' '), fill='#efe0c5', anchor='lm')
        for facing in range(4):
            source = south_path(kind) if facing == 0 else OUT / f'{kind}_{facing}.png'
            with Image.open(source) as image:
                sprite = image.resize((image.width * zoom, image.height * zoom), Image.Resampling.NEAREST)
            x = margin + label_w + facing * column_w + (column_w - sprite.width) // 2
            sheet.paste(sprite, (x, y + height - row_gap - sprite.height + 3), sprite)
        y += height
    sheet.save(path)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--preview', type=Path, help='Optional contact sheet output path')
    args = parser.parse_args()
    generate()
    verify()
    if args.preview:
        preview(args.preview)
