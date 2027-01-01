"""Build the original, 16px-per-cell road elbow atlas with Pillow.

    python art/source/road_turns.py

Each orientation takes 16 columns, in 4x4 footprint order (x + 4*y).
Facing starts east/south and rotates clockwise. Rows 0–4 are the five asphalt
variants with the shaped kerbs; row 5 contains their shadows and lane dashes.
"""

import math
from pathlib import Path

from PIL import Image

from terrain import (
    CURB_DARK, CURB_DEEP, CURB_HI, CURB_LIGHT, CURB_MID, CURB_SHADE,
    CURB_SHADOW, LINE_HI, LINE_SHADE, LINE_SHADOW, TILE, VARIANT_COUNT,
    make_asphalt, mix, rgba,
)

OUT = Path(__file__).resolve().parents[2] / "src/Game/assets/original/seaside/road_turns.png"
SPAN = 4
SIZE = SPAN * TILE
OUTER = 56
INNER = OUTER - 3 * TILE
MEDIAN = (OUTER + INNER) / 2
LEAD = SIZE - OUTER
MEDIAN_LENGTH = 2 * LEAD + math.pi / 2 * MEDIAN
TRANSPARENT = (0, 0, 0, 0)


def rotate(x, y, turns):
    return ((x, y), (-y, x), (-x, -y), (y, -x))[turns]


def turn_coordinates(x, y):
    """Radial distance, inward normal, angle, and lead-in distance."""
    dx, dy = OUTER - x, OUTER - y
    if dx < 0:
        return dy, 0.0, 1.0, 0.0, dx
    if dy < 0:
        return dx, 1.0, 0.0, math.pi / 2, -dy
    radius = math.hypot(dx, dy)
    return radius, dx / radius, dy / radius, math.atan2(dx, dy), 0.0


def curb(distance, normal, joint, glint):
    """Match the two directional bevel profiles in terrain.py."""
    lit = (CURB_HI, CURB_LIGHT, CURB_SHADE, CURB_DARK)
    shaded = lit[::-1]
    if joint:
        lit = (CURB_LIGHT, CURB_MID, CURB_DARK, CURB_DEEP)
        shaded = lit[::-1]
    elif glint == 5:
        lit = (CURB_HI, CURB_HI, CURB_SHADE, CURB_DARK)
        shaded = lit[::-1]
    elif glint == 12:
        lit = (CURB_HI, CURB_LIGHT, CURB_MID, CURB_DARK)
        shaded = lit[::-1]
    nx, ny = normal
    # A south- or east-facing road interior gets the light edge first.
    shade = (1 - (nx + ny) / (abs(nx) + abs(ny))) / 2
    band = max(0, int(distance))
    return mix(lit[band], shaded[band], shade)


def render_pixel(x, y, px, py, turns, asphalt):
    radius, nx, ny, angle, lead = turn_coordinates(x, y)
    outer = radius >= MEDIAN
    edge = OUTER if outer else INNER
    distance = OUTER - radius if outer else radius - INNER
    coverage = min(255, max(0, round((distance + 0.5) * 255)))
    marking = TRANSPARENT
    if 4 <= distance < 6:
        marking = rgba(CURB_SHADOW, 92 if distance < 5 else 40)

    # An equal-pitch series of four dashes leaves a gap at both straight joins.
    length = LEAD + MEDIAN * angle + lead
    pitch = MEDIAN_LENGTH / 4
    if abs(length % pitch - pitch / 2) < 4:
        # The original dash has a two-pixel painted face and a soft bottom/right
        # shadow. Project that lighting direction onto the curved line.
        wx, wy = rotate(nx, ny, turns)
        cross = (MEDIAN - radius) * (-1 if wx + wy < 0 else 1)
        if -1 <= cross < 0:
            marking = rgba(LINE_HI)
        elif 0 <= cross < 1:
            marking = rgba(LINE_SHADE)
        elif 1 <= cross < 2:
            marking = rgba(LINE_SHADOW, 64)

    paving = [TRANSPARENT] * VARIANT_COUNT
    if coverage and distance < 4:
        if lead:
            along = px if abs(ny) > abs(nx) else py
            if turns % 2:
                along = py if abs(ny) > abs(nx) else px
            glint = along
        else:
            glint = int(edge * angle + LEAD) % TILE
        normal = rotate(nx if outer else -nx, ny if outer else -ny, turns)
        colour = curb(distance, normal, glint == 0, glint)
        paving = [rgba(colour, coverage)] * VARIANT_COUNT
    elif coverage:
        paving = [variant[py][px] for variant in asphalt]
    return paving, marking


def build_atlas():
    asphalt = [make_asphalt(variant) for variant in range(VARIANT_COUNT)]
    atlas = Image.new("RGBA", (4 * SPAN * SPAN * TILE, (VARIANT_COUNT + 1) * TILE))
    for turns in range(4):
        for y in range(SIZE):
            for x in range(SIZE):
                col = turns * SPAN * SPAN + x // TILE + SPAN * (y // TILE)
                # Rotate the shape only, leaving asphalt grain aligned with
                # the original terrain tiles it meets at straight seams.
                rx, ry = rotate(x % TILE - 7.5, y % TILE - 7.5, turns)
                px, py = int(rx + 7.5), int(ry + 7.5)
                paving, marking = render_pixel(x + 0.5, y + 0.5, px, py, turns, asphalt)
                for row, colour in enumerate((*paving, marking)):
                    atlas.putpixel((col * TILE + px, row * TILE + py), colour)
    return atlas


if __name__ == "__main__":
    build_atlas().save(OUT)
