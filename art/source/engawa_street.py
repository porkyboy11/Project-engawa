"""Engawa street furniture: eight original locale sprites in a single contact sheet.

Run `python -B art/source/engawa_street.py` from the repository root with Pillow.
Outputs a tight-review PNG in %TEMP% and the 8×1 atlas at
src/Game/assets/original/locales/engawa_street.png.
"""

import os
from pathlib import Path

from PIL import Image, ImageDraw

from joinery import finish, shade_rect, tone
from locale_pixels import (BLUE, GOLD, INK, MAPLE, MOSS, PLASTER, PURPLE, RED,
                           REED, SAKURA, SNOW, STONE, TEAL, TILE, WOOD, Pixels)

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'src/Game/assets/original/locales'
SIZE = (192, 176)
PIVOT = (96, 160)


# ── shared helpers ──────────────────────────────────────────────────────────

def _post_body(p, x, w, h, ramp, inset=2):
    """Vertical block with sunlit face, used by several street props."""
    p.shadow(x - w // 2 - 2, -3, w + 7, 7)
    p.panel(x - w // 2, -h, w, h, ramp)
    # sunlit left edge
    p.box(x - w // 2, -h + 2, 1, h - 3, ramp[4])
    p.box(x - w // 2 + 1, -h + 1, 1, h - 2, ramp[3])


def _metal_post(p, x, h, ramp=STONE):
    """Thin cylindrical metal post."""
    for v in range(h):
        r = max(1, round(3 * (1 - (v / max(1, h - 1)) ** 2) ** 0.5))
        for u in range(-r, r + 1):
            light = 26 - 8 * (u / max(1, r)) ** 2
            p.box(x + u, -v, 1, 1, tone(ramp, light + p.rng.uniform(-2, 2)))


def _paper_slip(p, x, y, w, h):
    """White slip pinned at top centre."""
    p.panel(x - w // 2, y - h, w, h, SNOW)
    p.box(x - w // 2 + 1, y - h, w - 2, 1, SNOW[4])
    # pin or tape
    p.box(x, y - h, 2, 2, GOLD[4])
    p.box(x, y - h + 1, 1, 1, GOLD[3])
    # faint text lines
    for ly in range(y - h + 4, y - 1, 3):
        p.box(x - w // 2 + 2, ly, w - 4, 1, PLASTER[2])


# ── assets ──────────────────────────────────────────────────────────────────

def red_postbox(p):
    """Classic round-top pillar box in vermilion red."""
    # body
    p.panel(-8, -44, 16, 44, RED)
    p.box(-9, -44, 18, 3, RED[0])
    p.box(-7, -41, 2, 6, RED[4])
    # dome top
    for v in range(11):
        span = round(10 * (1 - (v / 11) ** 2.2) ** 0.5)
        for u in range(-span, span + 1):
            light = 30 - 8 * (u / max(1, span)) ** 2 - v * 1.2
            p.box(u, -44 - v, 1, 1, tone(RED, light + p.rng.uniform(-2, 1)))
    # finial
    p.oval(-3, -56, 6, 6, RED[0])
    p.oval(-2, -55, 4, 4, RED[2])
    p.oval(-1, -54, 2, 2, GOLD[4])
    # mail slot
    p.box(-6, -29, 12, 3, RED[0])
    p.box(-5, -28, 10, 2, RED[1])
    p.box(-3, -29, 6, 1, STONE[1])
    # hooded slot cover
    p.poly([(-5, -32), (5, -32), (3, -28), (-3, -28)], RED[0])
    p.poly([(-4, -32), (4, -32), (2, -29), (-2, -29)], RED[3])
    # collection plate
    p.panel(-7, -22, 14, 8, SNOW)
    p.box(-6, -21, 12, 1, BLUE[1])
    p.box(-6, -20, 12, 1, BLUE[3])
    p.box(-5, -19, 10, 1, BLUE[4])
    for yy in (-21, -19):
        for xx in (-3, 2):
            p.box(xx, yy, 1, 1, INK)
    # base trim
    p.panel(-10, -2, 20, 4, RED)
    p.box(-10, -1, 20, 1, RED[4])


def navy_vending_machine(p):
    """Tall navy vending machine with illuminated drink rows."""
    w, h = 14, 48
    p.shadow(-w // 2 - 3, -3, w + 9, 7)
    # main body
    p.block(-w // 2, -h, w, h, 4, BLUE)
    p.panel(-w // 2 + 1, -h + 2, w - 2, h - 4, BLUE)
    # display area surround
    p.panel(-w // 2 + 1, -44, w - 2, 30, BLUE)
    p.box(-w // 2 + 2, -43, w - 4, 28, INK)
    # five drink rows
    for row, (ramp, label_color) in enumerate([
        (TEAL, TEAL[4]), (GOLD, GOLD[4]), (RED, RED[4]),
        (SNOW, SNOW[4]), (MOSS, MOSS[4]),
    ]):
        yy = -41 + row * 5
        for i in range(3):
            px = -5 + i * 5
            p.oval(px, yy, 5, 5, ramp[1])
            p.oval(px + 1, yy + 1, 3, 3, ramp[3])
            p.box(px + 2, yy + 1, 1, 1, ramp[4])
            # cap
            p.box(px + 1, yy, 3, 1, STONE[2])
    # lit panel glow
    p.lights.append((0, -27, 22))
    # coin slot and buttons
    p.panel(-w // 2 + 2, -11, w - 4, 3, STONE)
    for bx in (-3, 2):
        p.box(bx, -11, 1, 3, GOLD[3])
        p.box(bx, -11, 1, 1, GOLD[4])
    # dispensing tray
    p.box(-w // 2, -3, w, 3, BLUE[0])
    p.box(-w // 2 + 1, -2, w - 2, 2, BLUE[2])
    p.box(-4, -2, 8, 1, STONE[3])
    p.box(-3, -1, 6, 1, STONE[4])


def timber_bench(p):
    """Slatted timber bench with armrests, warm sunlit wood."""
    # shadow
    p.shadow(-22, -4, 48, 8)
    # legs
    for x in (-18, -6, 6, 18):
        p.panel(x - 2, -11, 5, 12, WOOD)
        p.box(x - 1, -10, 3, 1, WOOD[4])
    # seat slats
    for y in (-12, -8):
        p.panel(-20, y, 41, 4, WOOD)
        p.box(-19, y, 39, 1, WOOD[4])
    # armrests
    for x in (-19, 15):
        p.plank(x, -20, 5, 10)
        p.box(x - 1, -21, 7, 2, WOOD[3])
        p.box(x - 1, -21, 4, 1, WOOD[4])
    # backrest (two rails)
    p.plank(-18, -28, 5, 17)
    p.plank(13, -28, 5, 17)
    p.plank(-19, -27, 39, 4)
    p.plank(-19, -19, 39, 3)
    p.box(-18, -26, 37, 1, WOOD[4])
    p.box(-18, -18, 37, 1, WOOD[4])


def lamp_post(p):
    """Cast-iron lamppost with warm paper lantern and planter at base."""
    # base planter
    p.shadow(-11, -4, 26, 8)
    stone_block(p, -10, -4, 21, 5)
    for x, h in [(-6, 7), (4, 9)]:
        p.shoots(x, 2, h, 6, MOSS, SAKURA, 4)
    # post
    _metal_post(p, 0, 52, STONE)
    # bracket arms
    for d in (-1, 1):
        p.line([(0, -47), (d * 13, -52)], STONE[1], 2)
        p.box(d * 12, -53, 3, 3, STONE[3])
        p.box(d * 12, -53, 2, 1, STONE[4])
    # lantern
    p.lantern(0, -50, GOLD, 10)
    # ornamental ring
    p.oval(-5, -32, 10, 4, STONE[2])
    p.oval(-4, -31, 8, 2, STONE[4])
    # finial cap
    p.oval(-3, -57, 6, 5, STONE[1])
    p.oval(-2, -56, 3, 3, GOLD[4])


def bus_stop_sign(p):
    """Round bus stop sign on a pole, with route info plate."""
    # pole
    p.shadow(-5, -3, 14, 6)
    _metal_post(p, -2, 60, STONE)
    # round sign
    p.oval(-18, -58, 33, 33, BLUE[0])
    p.oval(-17, -57, 31, 31, BLUE[3])
    p.oval(-16, -56, 29, 29, BLUE[4])
    # Keep the pictogram clear of the rim after reduction to native size.
    p.box(-11, -50, 19, 16, BLUE[0])
    p.box(-9, -47, 15, 6, SNOW[4])
    p.box(-9, -38, 4, 2, GOLD[4])
    p.box(2, -38, 4, 2, GOLD[4])
    for x in (-9, 2):
        p.box(x, -34, 4, 3, INK)
    # route plate below
    p.panel(-8, -15, 12, 16, SNOW)
    p.box(-7, -14, 10, 1, BLUE[3])
    for yy in (-11, -9, -7, -5):
        p.box(-6, yy, 8, 1, BLUE[1])
    # bracket
    p.line([(-3, -28), (-3, -18)], STONE[1], 3)
    p.box(-4, -20, 3, 3, STONE[2])


def timetable_shelter(p):
    """Small bus shelter with slate roof, glazed panels and a posted timetable."""
    w, roof_h = 54, 12
    # shadow
    p.shadow(-w // 2 - 5, -4, w + 14, 9)
    # back wall posts
    pillar_positions = [(-w // 2 + 4, 0), (w // 2 - 3, 0)]
    for px, bottom in pillar_positions:
        p.panel(px - 2, bottom - 36, 5, 37, WOOD)
        p.box(px - 1, bottom - 36, 3, 1, WOOD[4])
    # glazed panels (back wall)
    for px, py, pw, ph in [(-20, -32, 16, 24), (4, -32, 16, 24)]:
        p.panel(px - 2, py - 2, pw + 4, ph + 5, WOOD)
        shade_rect(p, px - 2, py, pw + 4, ph, 0.42)
        p.box(px, py, pw, ph, '#1b2031')
        for v in range(1, ph - 1):
            for u in range(1, pw - 1):
                light = 22 - 10 * v / ph + 2 * (u + v * 0.75) % 3
                p.box(px + u, py + v, 1, 1, tone(
                    ('#1b2031', '#283742', '#406477', '#81a7a3', '#bad2b3'), light))
        p.line([(px + 3, py + 10), (px + 10, py + 3)], TEAL[3])
    # side panels
    p.panel(-w // 2 - 2, -32, 5, 25, WOOD)
    p.box(-w // 2 - 1, -31, 3, 23, '#1b2031')
    for v in range(1, 22):
        for u in range(1, 3):
            p.box(-w // 2 + u, -32 + v, 1, 1,
                  tone(('#1b2031', '#283742', '#406477', '#81a7a3', '#bad2b3'),
                       22 - 8 * v / 22 + p.rng.uniform(-1, 1)))
    # roof support beams
    p.panel(-w // 2, -37, w + 1, 4, WOOD)
    p.box(-w // 2, -37, w + 1, 1, WOOD[4])
    # slate roof
    p.roof(-w // 2 - 3, -48, w + 9, roof_h, TILE, 10, 0)
    # timetable posted on left panel
    p.panel(-15, -30, 12, 16, SNOW)
    p.box(-14, -29, 10, 1, BLUE[3])
    for yy in (-26, -23, -20, -17):
        p.box(-13, yy, 8, 1, BLUE[1])
        if yy == -23:
            p.box(-11, yy, 4, 1, RED[3])
    # bench inside
    for lx in (-14, 12):
        p.panel(lx, -8, 4, 9, WOOD)
    p.panel(-17, -11, 35, 5, WOOD)
    p.box(-16, -10, 32, 1, WOOD[4])


def parked_bicycle(p):
    """Mama-chari bicycle on its kickstand, three-quarter view."""
    # shadow
    p.shadow(-24, -3, 52, 7)
    # wheels
    for wx, wy in [(-15, 0), (16, 0)]:
        for r in range(9, 11):
            p.oval(wx - r, wy - r, r * 2 + 1, r * 2 + 1,
                   INK if r == 9 else STONE[0])
        p.oval(wx - 7, wy - 7, 15, 15, STONE[3])
        p.oval(wx - 3, wy - 3, 7, 7, STONE[4])
        # spokes
        for angle in (0, 45, 90, 135):
            p.box(wx + round(2.5 * (angle == 135)),
                  wy + round(2.5 * (angle == 0)), 1, 1, STONE[1])
    # frame — navy-ish
    frame = BLUE
    p.line([(-14, -6), (-6, -18), (14, -18), (16, -8), (19, -1)],
           frame[1], 3)
    p.line([(-6, -18), (3, -11), (8, -2)],
           frame[1], 3)
    p.line([(14, -18), (8, -2)],
           frame[1], 2)
    # chainring
    p.oval(4, -7, 9, 9, STONE[2])
    p.oval(6, -5, 4, 4, STONE[4])
    # handlebars
    p.line([(-14, -6), (-19, -17), (-24, -15)],
           STONE[1], 2)
    p.box(-25, -18, 7, 3, STONE[3])
    p.box(-24, -17, 4, 1, STONE[4])
    # seat
    p.line([(1, -20), (3, -25)], frame[1], 2)
    p.oval(-3, -26, 13, 6, frame[0])
    p.oval(-2, -26, 10, 4, frame[3])
    p.box(-1, -25, 6, 1, frame[4])
    # rear rack
    p.line([(16, -8), (22, -13)], frame[1], 2)
    p.panel(18, -21, 12, 10, frame)
    p.box(19, -20, 10, 1, frame[4])
    # basket (front)
    p.line([(-24, -15), (-24, -26)], WOOD[1], 2)
    p.panel(-30, -24, 13, 10, WOOD, 5)
    p.box(-29, -24, 11, 1, WOOD[4])
    p.line([(-23, -14), (-15, -9), (-15, 0)], STONE[1], 3)
    p.line([(-20, -15), (-8, -22)], STONE[1], 3)
    # kickstand
    p.line([(8, -2), (12, 2)], STONE[1], 2)
    # chain
    p.oval(3, -3, 12, 3, STONE[1])
    p.oval(4, -2, 9, 1, STONE[3])


def noticeboard(p):
    """Free-standing timber noticeboard with pinned slips and a small roof."""
    w, post_h = 28, 24
    # shadow
    p.shadow(-w // 2 - 4, -4, w + 14, 9)
    # legs
    for lx in (-w // 2 + 4, w // 2 - 3):
        _post_body(p, lx, 5, post_h, WOOD)
    # board
    p.panel(-w // 2, -post_h - 22, w, 28, WOOD, 12)
    p.box(-w // 2 + 2, -post_h - 20, w - 4, 24, MOSS[1])
    p.box(-w // 2 + 3, -post_h - 19, w - 6, 22, MOSS[2])
    # pinned papers
    papers = [
        (-9, -post_h - 5, 10, 12, SNOW),
        (3, -post_h - 7, 8, 9, BLUE),
        (-1, -post_h - 16, 9, 8, RED),
        (6, -post_h - 18, 7, 10, GOLD),
        (-10, -post_h - 15, 6, 6, PLASTER),
    ]
    for px, py, pw, ph, ramp in papers:
        p.panel(px, py, pw, ph, ramp)
        p.box(px + 1, py, pw - 2, 1, ramp[4])
        # pin
        p.box(px + pw // 2, py, 1, 2, GOLD[4])
        # text lines
        for ly in range(py + 3, py + ph - 1, 3):
            p.box(px + 2, ly, pw - 4, 1,
                  SNOW[4] if ramp == SNOW else ramp[3])
    # small roof
    p.panel(-w // 2 - 2, -post_h - 26, w + 6, 4, WOOD)
    p.box(-w // 2 - 2, -post_h - 26, w + 6, 1, WOOD[4])
    p.roof(-w // 2 - 5, -post_h - 34, w + 12, 8, RED, 7, 0)
    # cross brace
    p.line([(-w // 2 + 3, -6), (w // 2 - 2, -13)], WOOD[1], 2)
    p.line([(-w // 2 + 3, -13), (w // 2 - 2, -6)], WOOD[1], 2)
    p.box(-1, -10, 2, 2, WOOD[3])


# ── stone block helper (gleaned from locale_scenery) ────────────────────────

def stone_block(p, x, y, w, h):
    import grove
    GRANITE = grove.colors('2c2b37 41404a 555660 717270 949280 b8af93 d6cbaa')
    p.box(x, y, w, h, GRANITE[0])
    p.box(x + 1, y + 1, w - 2, h - 2, GRANITE[2])
    p.box(x + 1, y + 1, w // 2, h - 2, GRANITE[3])
    p.box(x + 1, y, w - 3, 1, GRANITE[4])
    p.box(x + 1, y, w // 3, 1, GRANITE[5])
    for _ in range(w * h // 4):
        u, v = p.rng.randrange(1, w - 1), p.rng.randrange(1, h - 1)
        t = p.rng.choice((1, 2, 3)) + int(u < w // 2)
        p.box(x + u, y + v, 1, 1, GRANITE[t])


# ── contact sheet ──────────────────────────────────────────────────────────

SPRITES = [
    ('Red postbox', red_postbox),
    ('Navy vending machine', navy_vending_machine),
    ('Timber bench', timber_bench),
    ('Lamp post', lamp_post),
    ('Bus stop sign', bus_stop_sign),
    ('Timetable shelter', timetable_shelter),
    ('Parked bicycle', parked_bicycle),
    ('Noticeboard', noticeboard),
]


def draw_all():
    """Return a list of (name, finished RGBA Image) pairs."""
    images = []
    # Native pixels, relative to a 16x24 resident. Anchor the bases together
    # rather than letting shadow extents dictate the depth sort.
    sizes = [(13, 19), (24, 30), (34, 16), (22, 43), (18, 32), (53, 43), (31, 19), (32, 33)]
    for idx, (name, draw_fn) in enumerate(SPRITES):
        p = Pixels(SIZE, PIVOT, seed=idx * 71 + 811)
        draw_fn(p)
        original = finish(p)
        w, h = sizes[idx]
        scaled = original.crop(original.getbbox()).resize((w, h), Image.Resampling.NEAREST)
        img = Image.new('RGBA', SIZE)
        img.alpha_composite(scaled, (PIVOT[0] - w // 2, PIVOT[1] - h + 1))
        images.append((name, img))
    return images


def contact_sheet(images):
    """8 columns × 1 row atlas at native 192×176 per cell."""
    atlas = Image.new('RGBA', (len(images) * SIZE[0], SIZE[1]))
    for i, (_, img) in enumerate(images):
        atlas.alpha_composite(img, (i * SIZE[0], 0))
    return atlas


def tight_review_sheet(images):
    """Crop each sprite to its bounding box and pack tightly for review."""
    padding = 4
    label_h = 13
    rows = []
    for name, img in images:
        bbox = img.getbbox()
        if bbox is None:
            cropped = Image.new('RGBA', (2, 2))
        else:
            cropped = img.crop(bbox)
        w = max(cropped.width, len(name) * 6 + 4)
        strip = Image.new('RGBA', (w, cropped.height + label_h))
        draw = ImageDraw.Draw(strip)
        draw.rectangle((0, 0, w - 1, label_h - 1), fill=(0x2a, 0x2f, 0x36, 0xFF))
        draw.text((2, 0), name, fill=(0xF7, 0xE8, 0xCA))
        strip.alpha_composite(cropped, (0, label_h))
        rows.append(strip)
    # pack into a single wide image
    total_w = sum(r.width for r in rows) + padding * (len(rows) + 1)
    total_h = max(r.height for r in rows) + padding * 2
    canvas = Image.new('RGBA', (total_w, total_h), (0x22, 0x2A, 0x2E, 0xFF))
    x = padding
    for row in rows:
        canvas.alpha_composite(row, (x, padding))
        x += row.width + padding
    return canvas


def main():
    ASSETS.mkdir(parents=True, exist_ok=True)
    images = draw_all()

    # Save the 8×1 atlas
    atlas = contact_sheet(images)
    atlas_path = ASSETS / 'engawa_street.png'
    atlas.save(atlas_path)
    print(f'Saved atlas: {atlas_path} ({atlas.width}×{atlas.height})')

    # Save tight review PNG in temp
    review = tight_review_sheet(images)
    tmp = Path(os.environ.get('TEMP', os.environ.get('TMP', '.')))
    review_path = tmp / 'engawa_street_review.png'
    review.save(review_path)
    print(f'Review sheet: {review_path} ({review.width}×{review.height})')
    return str(review_path)


if __name__ == '__main__':
    main()
