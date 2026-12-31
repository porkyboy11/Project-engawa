"""Original Project Engawa seaside terrain atlas (16px tiles, Pillow only).

Rebuild and verify:
    python art/source/terrain.py

Writes only:
    src/Game/assets/original/seaside/terrain.png

Atlas layout: 16 columns x 9 rows of 16x16 tiles (256x144, RGBA).

    rows 0..4   Base tiles, cols 0..5 opaque; cols 6..15 unused/transparent.
                 0 grass, 1 dirt path, 2 sand, 3 water, 4 asphalt, 5 wood decking
                Row 0 is the canonical variant; rows 1..4 are subtle variations.
    row 5       Grass overlay, 16 masks (over sand): organic shaded edge.
    row 6       Dirt-path overlay, 16 masks: rounded earthen rim.
    row 7       Water overlay, 16 masks: foam + shallow aqua edge.
    row 8       Road markings, cols 0..5; cols 6..15 unused/transparent.
                 0 horizontal top curb, 1 horizontal dashed centre line,
                 2 horizontal bottom curb, 3 vertical left curb,
                 4 vertical dashed centre line, 5 vertical right curb.

Overlay mask convention (column == mask): NW=1, NE=2, SW=4, SE=8, where a
set bit fills that 8x8 quadrant. Column 0 is fully transparent; column 15 is
fully opaque and identical to the matching row-0 base tile. Contours always
cross shared tile edges at the edge midpoint, perpendicular to that edge, so
neighbouring masks join cleanly without corner notches. Diagonal masks use
two separate rounded corner pools rather than a hard diagonal seam.

All pixels are generated here from fixed seeds; no external art is read.
"""
from pathlib import Path
import math
import random

from PIL import Image

TILE = 16
COLS = 16
ROWS = 9
OUT = Path(__file__).resolve().parents[2] / 'src/Game/assets/original/seaside/terrain.png'

# Material ids, matching the base-tile column order in row 0.
GRASS, PATH, SAND, WATER, ASPHALT, WOOD = range(6)
MATERIALS = (GRASS, PATH, SAND, WATER, ASPHALT, WOOD)
VARIANT_COUNT = 5  # row 0 canonical + rows 1..4 alternates


# ---------------------------------------------------------------------------
# Small helpers
# ---------------------------------------------------------------------------

def rgb(value):
    """'rrggbb' -> (r, g, b)."""
    return (int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16))


def rgba(colour, alpha=255):
    return (colour[0], colour[1], colour[2], alpha)


def mix(a, b, t):
    """Mix two RGB colours without rounding drift at the extremes."""
    return (
        round(a[0] + (b[0] - a[0]) * t),
        round(a[1] + (b[1] - a[1]) * t),
        round(a[2] + (b[2] - a[2]) * t),
    )


def blank_tile():
    return [[(0, 0, 0, 0) for _ in range(TILE)] for _ in range(TILE)]


def put(tile, x, y, colour, alpha=255):
    """Set a wrapped pixel from an RGB tuple."""
    tile[y % TILE][x % TILE] = rgba(colour, alpha)


def smooth(t):
    return t * t * (3.0 - 2.0 * t)


def periodic_fbm(rng, octaves):
    """Tileable value-noise fBm on a 16x16 torus.

    octaves: sequence of (cells_x, cells_y, weight). Each cell count must
    divide TILE so lattice wrapping is exact.
    """
    total_weight = sum(weight for _, _, weight in octaves)
    lattices = []
    for cells_x, cells_y, weight in octaves:
        assert TILE % cells_x == 0 and TILE % cells_y == 0
        lattice = [[rng.random() for _ in range(cells_x)] for _ in range(cells_y)]
        lattices.append((lattice, cells_x, cells_y, weight / total_weight))

    values = [[0.0] * TILE for _ in range(TILE)]
    for y in range(TILE):
        for x in range(TILE):
            value = 0.0
            for lattice, cells_x, cells_y, weight in lattices:
                fx = (x + 0.5) / TILE * cells_x
                fy = (y + 0.5) / TILE * cells_y
                ix = int(math.floor(fx))
                iy = int(math.floor(fy))
                tx = smooth(fx - ix)
                ty = smooth(fy - iy)
                x0, x1 = ix % cells_x, (ix + 1) % cells_x
                y0, y1 = iy % cells_y, (iy + 1) % cells_y
                top = lattice[y0][x0] * (1.0 - tx) + lattice[y0][x1] * tx
                bottom = lattice[y1][x0] * (1.0 - tx) + lattice[y1][x1] * tx
                value += weight * (top * (1.0 - ty) + bottom * ty)
            values[y][x] = value
    return values


def hash01(x, y, salt=0):
    """Stable integer hash in [0, 1), used for tiny edge-colour variation."""
    n = (x * 374761393 + y * 668265263 + salt * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return (n & 0xFFFF) / 65535.0


# ---------------------------------------------------------------------------
# Shared palette: anchored to coast.png, pushed a little deeper and richer.
# ---------------------------------------------------------------------------

INK = rgb('2f273b')          # warm plum shadow used under overlays
COOL_SHADOW = rgb('223444')  # wet / shaded edge under water

# Grass
G_DEEP = rgb('487649')
G_SHADOW = rgb('56844f')
G_DARK = rgb('689556')
G_BASE = rgb('80a95d')
G_LIGHT = rgb('8fb665')
G_HI = rgb('9fc26c')
G_BLADE = rgb('b3d177')
G_PALE = rgb('c8df85')
G_FLOWER_CREAM = rgb('fff4cc')
G_FLOWER_YELLOW = rgb('ffd76a')
G_FLOWER_CORAL = rgb('f3a88c')
G_LIP_DEEP = rgb('446f47')
G_LIP = rgb('54824d')
G_LIP_LIGHT = rgb('629053')
G_EDGE_BLADE = rgb('7ca65c')

# Dirt path
P_DEEP = rgb('8b6c5b')
P_SHADE = rgb('b08d68')
P_DARK = rgb('c3a06f')
P_BASE = rgb('d7b780')
P_LIGHT = rgb('e3c58c')
P_HI = rgb('f2d79f')
P_PALE = rgb('fae6b8')
P_PEBBLE_HI = rgb('f8e2b8')
P_PEBBLE = rgb('c9a97b')
P_PEBBLE_SH = rgb('9b7b60')
P_GRIT_DARK = rgb('b18e66')
P_GRIT_LIGHT = rgb('f1d6a0')
P_LIP_DEEP = rgb('74584e')
P_LIP = rgb('846555')
P_RIM_MID = rgb('a68567')
P_RIM_LIGHT = rgb('b1906d')
P_BEVEL = rgb('c9a87b')

# Sand
S_DEEP = rgb('cda06f')
S_SHADE = rgb('d9ae76')
S_DARK = rgb('e4bc84')
S_BASE = rgb('f1d192')
S_LIGHT = rgb('f7dca4')
S_HI = rgb('ffecb8')
S_PALE = rgb('fff4cd')
S_ROSE = rgb('e2a186')

# Water (teal, deeper troughs, warm cream foam)
W_DEEPEST = rgb('1d5c79')
W_DEEP = rgb('236884')
W_SHADE = rgb('2a7791')
W_BASE = rgb('31889e')
W_MID = rgb('3b9ba9')
W_MID_LIGHT = rgb('47adaf')
W_AQUA = rgb('5cc5bd')
W_LIGHT = rgb('74d3c6')
W_PALE = rgb('97e3d3')
W_FOAM = rgb('d9f7dd')
W_CREAM = rgb('f9fbdf')
W_FOAM_LIGHT = rgb('e3f8d9')
W_PALE_FOAM = rgb('b5eeda')
W_AQUA_FOAM = rgb('92e0d0')
W_SHALLOW_LIGHT = rgb('73d3c5')
W_SHALLOW = rgb('5cc5bd')

# Asphalt
A_DEEP = rgb('666877')
A_DARK = rgb('71737f')
A_SHADE = rgb('797b85')
A_BASE = rgb('81828a')
A_LIGHT = rgb('8b8c93')
A_HI = rgb('96979c')
A_PALE = rgb('a7a6a7')
A_WARM = rgb('8a848a')

# Wood decking
WD_SEAM = rgb('583a39')
WD_JOINT_DARK = rgb('69453e')
WD_JOINT_LIGHT_TOP = rgb('d29c69')
WD_JOINT_LIGHT_BOT = rgb('c89263')
WD_NAIL = rgb('563837')
WD_HI_TOP = rgb('dca873')
WD_HI_BOT = rgb('d39e6c')
WD_BODY_TOP = rgb('b47f5b')
WD_BODY_BOT = rgb('aa7656')
WD_LOWER_TOP = rgb('9b6851')
WD_LOWER_BOT = rgb('925f4c')
WD_GRAIN_LIGHT = rgb('c59063')
WD_GRAIN_DARK = rgb('95644d')
WD_PALE = rgb('edc58b')

# Road marking palette
CURB_HI = rgb('f7edcf')
CURB_LIGHT = rgb('e9dbb8')
CURB_MID = rgb('d2c3a2')
CURB_SHADE = rgb('a99f96')
CURB_DARK = rgb('6f7080')
CURB_DEEP = rgb('5b5d71')
CURB_SHADOW = rgb('33354a')
LINE_HI = rgb('f2e6c6')
LINE_SHADE = rgb('d3c6a5')
LINE_SHADOW = rgb('2e3045')


# ---------------------------------------------------------------------------
# Base tiles (opaque, seamless on a 16px torus)
# ---------------------------------------------------------------------------

def add_blossom(tile, x, y, petal, accent):
    """A 3-pixel blossom speck; tiny enough to stay texture, not a prop."""
    put(tile, x, y, petal)
    put(tile, x + 1, y, accent)
    put(tile, x, y + 1, G_DEEP)


def make_grass(variant):
    rng = random.Random(1103 + variant * 101)
    noise = periodic_fbm(rng, [(2, 2, 0.14), (4, 4, 0.56), (8, 8, 0.30)])
    tile = blank_tile()
    for y in range(TILE):
        for x in range(TILE):
            v = noise[y][x]
            if v < 0.30:
                c = G_DEEP
            elif v < 0.46:
                c = G_DARK
            elif v < 0.67:
                c = G_BASE
            elif v < 0.83:
                c = G_LIGHT
            else:
                c = G_HI
            tile[y][x] = rgba(mix(c, G_BASE, 0.40))

    # Short blades, wrapped so the tile stays seamless.
    for i in range(4):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        dx = rng.choice((-1, 1))
        put(tile, x, y, G_BLADE if i % 2 == 0 else G_HI)
        put(tile, x + dx, y - 1, G_LIGHT)
    for i in range(4):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        dx = rng.choice((-1, 1))
        put(tile, x, y, G_SHADOW)
        put(tile, x + dx, y + 1, G_DEEP)
    for _ in range(3):
        put(tile, rng.randrange(TILE), rng.randrange(TILE), rng.choice((G_BLADE, G_PALE)))
    for _ in range(3):
        put(tile, rng.randrange(TILE), rng.randrange(TILE), rng.choice((G_DEEP, G_SHADOW)))

    # Sparse tiny flowers in some alternates; the canonical tile stays plain.
    if variant == 1:
        add_blossom(tile, rng.randrange(TILE), rng.randrange(TILE), G_FLOWER_CREAM, G_FLOWER_YELLOW)
    elif variant == 3:
        add_blossom(tile, rng.randrange(TILE), rng.randrange(TILE), G_FLOWER_YELLOW, G_FLOWER_CREAM)
    elif variant == 4:
        add_blossom(tile, rng.randrange(TILE), rng.randrange(TILE), G_FLOWER_CORAL, G_FLOWER_CREAM)
    return tile


def make_path(variant):
    rng = random.Random(2207 + variant * 97)
    noise = periodic_fbm(rng, [(2, 2, 0.15), (4, 4, 0.55), (8, 8, 0.30)])
    tile = blank_tile()
    for y in range(TILE):
        for x in range(TILE):
            v = noise[y][x]
            if v < 0.27:
                c = P_SHADE
            elif v < 0.46:
                c = P_DARK
            elif v < 0.72:
                c = P_BASE
            elif v < 0.88:
                c = P_LIGHT
            else:
                c = P_HI
            tile[y][x] = rgba(c)

    # Small rounded pebbles: highlight top-left, shade bottom-right.
    pebble_count = 3 if variant != 2 else 2
    for i in range(pebble_count):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        if i % 2 == 0:
            put(tile, x, y, P_PEBBLE_HI)
            put(tile, x + 1, y, P_PEBBLE)
            put(tile, x, y + 1, P_PEBBLE)
            put(tile, x + 1, y + 1, P_PEBBLE_SH)
        else:
            put(tile, x, y, P_PEBBLE_HI)
            put(tile, x + 1, y, P_PEBBLE)
            put(tile, x + 1, y + 1, P_PEBBLE_SH)

    # Grit, short pressed-earth marks.
    for _ in range(7):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        put(tile, x, y, rng.choice((P_GRIT_DARK, P_GRIT_LIGHT, P_GRIT_DARK)))
    for i in range(3):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        put(tile, x, y, P_GRIT_DARK if i else P_SHADE)
        put(tile, x + 1, y, P_SHADE if i else P_GRIT_DARK)
    return tile


def make_sand(variant):
    rng = random.Random(3301 + variant * 103)
    # Fewer cells in x than y gives soft, mostly horizontal wind ripples.
    noise = periodic_fbm(rng, [(2, 4, 0.20), (4, 8, 0.55), (8, 8, 0.25)])
    tile = blank_tile()
    for y in range(TILE):
        for x in range(TILE):
            v = noise[y][x]
            if v < 0.23:
                c = S_SHADE
            elif v < 0.42:
                c = S_DARK
            elif v < 0.69:
                c = S_BASE
            elif v < 0.86:
                c = S_LIGHT
            else:
                c = S_HI
            tile[y][x] = rgba(c)

    # Light ripple glints and darker troughs, all short and wrapped.
    for _ in range(4):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        length = rng.choice((2, 3, 4))
        for k in range(length):
            if tile[y][(x + k) % TILE][:3] in (S_DARK, S_BASE, S_SHADE):
                put(tile, x + k, y, S_HI if k < length - 1 else S_LIGHT)
    for _ in range(3):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        length = rng.choice((2, 3))
        for k in range(length):
            put(tile, x + k, y, S_SHADE if k == 0 else S_DARK)
    for _ in range(6):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        put(tile, x, y, rng.choice((S_HI, S_PALE, S_LIGHT, S_LIGHT)))

    # A rare shell or coral fleck, only in alternates.
    if variant in (1, 3, 4):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        put(tile, x, y, S_ROSE)
        put(tile, x + 1, y, S_PALE)
    return tile


def water_t(x, y):
    """Wavy horizontal phase in [0, 16) for the shared water band pattern."""
    px, py = x + 0.5, y + 0.5
    phase = 2.0 * math.pi * px / TILE
    return (py + 1.05 * math.sin(phase + 0.45) + 0.40 * math.sin(2.0 * phase + 1.25)) % TILE


def water_band_colour(t):
    """Calm teal strata: deep trough, base water, soft mid-water crest."""
    if t < 2.5:
        return W_DEEP
    if t < 3.8:
        return W_SHADE
    if t < 6.6:
        return W_BASE
    if t < 7.7:
        return W_MID
    if t < 9.4:
        return W_MID_LIGHT
    if t < 10.5:
        return W_MID
    if t < 14.0:
        return W_BASE
    if t < 15.4:
        return W_SHADE
    return W_DEEP


def make_water(variant):
    rng = random.Random(4409 + variant * 107)
    tile = blank_tile()
    ts = [[water_t(x, y) for x in range(TILE)] for y in range(TILE)]
    for y in range(TILE):
        for x in range(TILE):
            tile[y][x] = rgba(mix(water_band_colour(ts[y][x]), W_BASE, 0.76))

    # Follow the crest/trough row column by column so wave glints ride the band.
    crest_y = [min(range(TILE), key=lambda y: abs(ts[y][x] - 8.55)) for x in range(TILE)]
    trough_y = [min(range(TILE), key=lambda y: abs(ts[y][x] - 1.10)) for x in range(TILE)]

    # Sparse variant-specific crest dashes. The base banding stays fixed so
    # any two water variants tile together without a visible phase jump.
    dash_count = 1 + (variant % 2)
    for i in range(dash_count):
        x0 = rng.randrange(TILE)
        length = rng.choice((2, 2, 3, 4))
        offset = rng.randrange(-6, 6)
        for k in range(length):
            x = (x0 + k) % TILE
            y = (crest_y[x] + offset) % TILE
            if offset == 0:
                c = W_LIGHT if k in (0, length - 1) else W_AQUA
                if k == 1 and i % 2 == 0:
                    c = W_PALE
            else:
                c = W_AQUA if k in (0, length - 1) else W_LIGHT
            put(tile, x, y, c)

    # Tiny bright glints on the crest and deep dashes in the trough.
    for _ in range(2):
        x = rng.randrange(TILE)
        put(tile, x, rng.randrange(TILE), rng.choice((W_PALE, W_LIGHT)))
    for _ in range(2):
        x0 = rng.randrange(TILE)
        length = rng.choice((2, 3))
        for k in range(length):
            x = (x0 + k) % TILE
            put(tile, x, trough_y[x] + variant, W_SHADE if k else W_DEEP)
    for _ in range(4):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        put(tile, x, y, rng.choice((W_LIGHT, W_MID_LIGHT, W_MID_LIGHT)))
    for _ in range(2):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        put(tile, x, y, rng.choice((W_SHADE, W_DEEP)))
    return tile


def make_asphalt(variant):
    rng = random.Random(5501 + variant * 109)
    noise = periodic_fbm(rng, [(2, 2, 0.20), (4, 4, 0.50), (8, 8, 0.30)])
    tile = blank_tile()
    for y in range(TILE):
        for x in range(TILE):
            v = noise[y][x]
            if v < 0.34:
                c = A_SHADE
            elif v < 0.72:
                c = A_BASE
            else:
                c = A_LIGHT
            tile[y][x] = rgba(c)

    # Fine aggregate, deliberately low contrast so road markings stay readable.
    specks = (
        [A_DARK] * 4 + [A_DEEP] * 2 + [A_LIGHT] * 4 + [A_HI] * 3
        + [A_PALE] * 1 + [A_WARM] * 2
    )
    rng.shuffle(specks)
    for c in specks:
        put(tile, rng.randrange(TILE), rng.randrange(TILE), c)
    for _ in range(3):
        x, y = rng.randrange(TILE), rng.randrange(TILE)
        put(tile, x, y, rng.choice((A_DARK, A_HI)))
        put(tile, x + 1, y, rng.choice((A_LIGHT, A_SHADE)))
    return tile


def make_wood(variant):
    rng = random.Random(6607 + variant * 113)
    # Two boards per tile, 8px pitch. Butt joints are staggered and only some
    # alternates carry one on a given board, so mixed tiles read as long
    # decking planks instead of a brick grid.
    top_joint = (11, None, 7, None, 5)[variant]
    bottom_joint = (None, 4, None, 12, 2)[variant]
    tile = blank_tile()

    for start, joint, is_top in ((0, top_joint, True), (8, bottom_joint, False)):
        body = WD_BODY_TOP if is_top else WD_BODY_BOT
        hi = WD_HI_TOP if is_top else WD_HI_BOT
        lower = WD_LOWER_TOP if is_top else WD_LOWER_BOT
        joint_light = WD_JOINT_LIGHT_TOP if is_top else WD_JOINT_LIGHT_BOT

        for x in range(TILE):
            tile[start][x] = rgba(hi)
            for y in range(start + 1, start + 6):
                tile[y][x] = rgba(body)
            tile[start + 6][x] = rgba(lower)
            tile[start + 7][x] = rgba(WD_SEAM)

        # A few glints along the lit top edge of the board.
        for k in range(2):
            x = rng.randrange(TILE)
            put(tile, x, start, WD_PALE)
            put(tile, x + 1, start, WD_PALE if k == 0 else hi)

        # Grain dashes, 2-4px, on body rows.
        for k in range(5):
            x0 = rng.randrange(TILE)
            length = rng.choice((2, 3, 4))
            y = start + rng.choice((1, 2, 3, 4))
            colour = WD_GRAIN_LIGHT if k < 3 else WD_GRAIN_DARK
            for j in range(length):
                x = (x0 + j) % TILE
                if joint is not None and x in (joint, (joint + 1) % TILE):
                    continue
                tile[y][x] = rgba(colour)

        if joint is not None:
            # Butt joint with a lit bevel on its right side.
            for y in range(start, start + 7):
                tile[y][joint] = rgba(WD_JOINT_DARK)
            for y in range(start + 1, start + 6):
                tile[y][(joint + 1) % TILE] = rgba(joint_light)
            # Two tiny nails either side of the joint.
            for dx in (-2, 2):
                put(tile, joint + dx, start + 2, WD_NAIL)
    return tile


BASE_MAKERS = (make_grass, make_path, make_sand, make_water, make_asphalt, make_wood)


def build_base_tiles():
    """Return {material_id: [variant 0..4 tiles]}."""
    return {mat: [BASE_MAKERS[mat](variant) for variant in range(VARIANT_COUNT)] for mat in MATERIALS}


# ---------------------------------------------------------------------------
# Overlay masks: rounded corner blobs + gently bowed half-mask bridges.
# ---------------------------------------------------------------------------

# A corner blob is a quarter-circle of radius 8px (half a tile) centred on
# its corner. It meets the two adjacent tile edges at their midpoints and is
# perpendicular to those edges there, which makes every mask pair join cleanly.
CORNER_CENTRES = {
    1: (0.0, 0.0),    # NW
    2: (16.0, 0.0),   # NE
    4: (0.0, 16.0),   # SW
    8: (16.0, 16.0),  # SE
}
MISSING_CORNER = {7: 8, 11: 4, 13: 2, 14: 1}
HALF_PHASE = {3: 2.75, 5: 0.55, 10: 1.85, 12: 4.25}
DIAGONAL_PAIRS = {6: (2, 4), 9: (1, 8)}


def half_boundary(s, phase):
    """Bowed edge for a two-adjacent-corner mask.

    Returns (offset from tile centre, derivative) in tile units. Both value
    and derivative vanish at s=0 and s=1, so the contour crosses the tile
    edge at its midpoint, perpendicular to the edge, with no kink.
    """
    w = math.sin(math.pi * s) ** 2
    a = (0.062 + 0.018 * math.sin(2.0 * math.pi * s + phase)
         + 0.009 * math.sin(4.0 * math.pi * s + phase * 1.7 + 0.6))
    da = (0.018 * 2.0 * math.pi * math.cos(2.0 * math.pi * s + phase)
          + 0.009 * 4.0 * math.pi * math.cos(4.0 * math.pi * s + phase * 1.7 + 0.6))
    dw = math.pi * math.sin(2.0 * math.pi * s)
    return w * a, dw * a + w * da


def mask_sdf(mask, x, y):
    """Signed distance in pixels from pixel centre to the mask contour.

    Positive inside the filled region, negative outside. Uses the full
    16x16 tile coordinate space so corners are anchored to tile corners.
    """
    if mask == 0:
        return -999.0
    if mask == 15:
        return 999.0
    px, py = x + 0.5, y + 0.5
    u, v = px / TILE, py / TILE

    if mask in CORNER_CENTRES:
        cx, cy = CORNER_CENTRES[mask]
        return 8.0 - math.hypot(px - cx, py - cy)

    if mask in DIAGONAL_PAIRS:
        a, b = DIAGONAL_PAIRS[mask]
        ca, cb = CORNER_CENTRES[a], CORNER_CENTRES[b]
        da = 8.0 - math.hypot(px - ca[0], py - ca[1])
        db = 8.0 - math.hypot(px - cb[0], py - cb[1])
        return max(da, db)  # union of two separate rounded corner pools

    if mask in MISSING_CORNER:
        cx, cy = CORNER_CENTRES[MISSING_CORNER[mask]]
        return math.hypot(px - cx, py - cy) - 8.0  # everything except the empty corner

    phase = HALF_PHASE[mask]
    if mask == 5:    # left half: u < 0.5 + b(v)
        b, db = half_boundary(v, phase)
        return (0.5 + b - u) * TILE / math.sqrt(1.0 + db * db)
    if mask == 10:   # right half: u > 0.5 - b(v)
        b, db = half_boundary(v, phase)
        return (u - (0.5 - b)) * TILE / math.sqrt(1.0 + db * db)
    if mask == 3:    # top half: v < 0.5 + b(u)
        b, db = half_boundary(u, phase)
        return (0.5 + b - v) * TILE / math.sqrt(1.0 + db * db)
    if mask == 12:   # bottom half: v > 0.5 - b(u)
        b, db = half_boundary(u, phase)
        return (v - (0.5 - b)) * TILE / math.sqrt(1.0 + db * db)
    raise ValueError(f'unhandled mask {mask}')


def edge_wobble(x, y, salt):
    """Subtle band-width variation so rims/foam feel organic, not drafted."""
    a = 2.0 * math.pi * (x * 0.19 + y * 0.13) + salt * 1.31
    b = 2.0 * math.pi * (x * 0.07 - y * 0.23) + salt * 0.77
    return 0.34 * math.sin(a) + 0.22 * math.sin(b)


# ---------------------------------------------------------------------------
# Overlay renderers
# ---------------------------------------------------------------------------

def render_grass_overlay(mask, base):
    """Lush grass with a dark lip and a soft warm shadow falling on sand."""
    if mask == 0:
        return blank_tile()
    if mask == 15:
        return [row[:] for row in base]
    tile = blank_tile()
    for y in range(TILE):
        for x in range(TILE):
            d = mask_sdf(mask, x, y)
            dw = d + edge_wobble(x, y, mask + 5)
            h = hash01(x, y, mask + 31)
            if d > 0.0:
                c = base[y][x][:3]
                if dw <= 1.25:
                    if h < 0.10:
                        c = G_LIP_DEEP
                    elif h < 0.55:
                        c = G_LIP
                    elif h < 0.86:
                        c = G_LIP_LIGHT
                    else:
                        c = G_EDGE_BLADE
                    tile[y][x] = rgba(c)
                elif dw <= 2.55:
                    tile[y][x] = rgba(mix(c, G_LIP_DEEP, 0.30))
                else:
                    tile[y][x] = base[y][x]
            else:
                t = -d
                if t <= 1.15:
                    tile[y][x] = rgba(INK, 104)
                elif t <= 2.35:
                    tile[y][x] = rgba(INK, 52)
    return tile


def render_path_overlay(mask, base):
    """Dirt path with a rounded, shaded earthen rim over grass or sand."""
    if mask == 0:
        return blank_tile()
    if mask == 15:
        return [row[:] for row in base]
    tile = blank_tile()
    for y in range(TILE):
        for x in range(TILE):
            d = mask_sdf(mask, x, y)
            dw = d + edge_wobble(x, y, mask + 17)
            h = hash01(x, y, mask + 47)
            if d > 0.0:
                c = base[y][x][:3]
                if dw <= 1.15:
                    c = P_LIP_DEEP if h < 0.40 else P_LIP
                elif dw <= 2.25:
                    c = P_RIM_MID if h < 0.35 else P_RIM_LIGHT
                elif dw <= 3.25:
                    c = P_BEVEL if h < 0.60 else mix(c, P_BEVEL, 0.45)
                tile[y][x] = rgba(c)
            else:
                t = -d
                if t <= 1.05:
                    tile[y][x] = rgba(INK, 100)
                elif t <= 2.10:
                    tile[y][x] = rgba(INK, 50)
    return tile


def render_water_overlay(mask, base):
    """Teal water with a cream foam line, pale foam and shallow aqua rim."""
    if mask == 0:
        return blank_tile()
    if mask == 15:
        return [row[:] for row in base]
    tile = blank_tile()
    for y in range(TILE):
        for x in range(TILE):
            d = mask_sdf(mask, x, y)
            dw = d + edge_wobble(x, y, mask + 29)
            h = hash01(x, y, mask + 61)
            if d > 0.0:
                c = base[y][x][:3]
                if dw <= 1.10:
                    if h < 0.72:
                        c = W_CREAM
                    elif h < 0.90:
                        c = W_FOAM_LIGHT
                    else:
                        c = W_PALE_FOAM
                elif dw <= 2.15:
                    if h < 0.20:
                        c = W_CREAM
                    elif h < 0.66:
                        c = W_PALE_FOAM
                    else:
                        c = W_AQUA_FOAM
                elif dw <= 3.30:
                    if h < 0.30:
                        c = W_SHALLOW_LIGHT
                    elif h < 0.72:
                        c = W_SHALLOW
                    else:
                        c = mix(c, W_SHALLOW, 0.50)
                tile[y][x] = rgba(c)
            else:
                t = -d
                if t <= 1.15:
                    tile[y][x] = rgba(COOL_SHADOW, 106)
                elif t <= 2.35:
                    tile[y][x] = rgba(COOL_SHADOW, 56)
    return tile


OVERLAY_SPECS = (
    (5, GRASS, render_grass_overlay),
    (6, PATH, render_path_overlay),
    (7, WATER, render_water_overlay),
)


# ---------------------------------------------------------------------------
# Row 8: road marking overlays
# ---------------------------------------------------------------------------

def make_horizontal_curb(top):
    """Curb strip along the top or bottom edge of a horizontal road."""
    tile = blank_tile()
    if top:
        rows = (0, 1, 2, 3)              # lit top edge -> dark lower edge
        shadow_rows = ((4, 92), (5, 40))
    else:
        rows = (12, 13, 14, 15)
        shadow_rows = ((11, 92), (10, 40))
    hi_row, light_row, shade_row, dark_row = rows

    for x in range(TILE):
        tile[hi_row][x] = rgba(CURB_HI)
        tile[light_row][x] = rgba(CURB_LIGHT)
        tile[shade_row][x] = rgba(CURB_SHADE)
        tile[dark_row][x] = rgba(CURB_DARK)
    for y, alpha in shadow_rows:
        for x in range(TILE):
            tile[y][x] = rgba(CURB_SHADOW, alpha)

    # One slab joint per 16px tile, aligned with the tile seam.
    tile[hi_row][0] = rgba(CURB_LIGHT)
    tile[light_row][0] = rgba(CURB_MID)
    tile[shade_row][0] = rgba(CURB_DARK)
    tile[dark_row][0] = rgba(CURB_DEEP)
    # A couple of tiny worn highlights keep the curb from looking stamped.
    tile[light_row][5] = rgba(CURB_HI)
    tile[shade_row][12] = rgba(CURB_MID)
    return tile


def make_vertical_curb(left):
    """Curb strip along the left or right edge of a vertical road."""
    tile = blank_tile()
    if left:
        cols = (0, 1, 2, 3)
        shadow_cols = ((4, 92), (5, 40))
    else:
        cols = (12, 13, 14, 15)
        shadow_cols = ((11, 92), (10, 40))
    hi_col, light_col, shade_col, dark_col = cols

    for y in range(TILE):
        tile[y][hi_col] = rgba(CURB_HI)
        tile[y][light_col] = rgba(CURB_LIGHT)
        tile[y][shade_col] = rgba(CURB_SHADE)
        tile[y][dark_col] = rgba(CURB_DARK)
    for x, alpha in shadow_cols:
        for y in range(TILE):
            tile[y][x] = rgba(CURB_SHADOW, alpha)

    # Slab joint on the tile seam.
    tile[0][hi_col] = rgba(CURB_LIGHT)
    tile[0][light_col] = rgba(CURB_MID)
    tile[0][shade_col] = rgba(CURB_DARK)
    tile[0][dark_col] = rgba(CURB_DEEP)
    tile[5][light_col] = rgba(CURB_HI)
    tile[12][shade_col] = rgba(CURB_MID)
    return tile


def make_horizontal_dash():
    """8px painted dash + 8px gap, 2px thick, with a soft drop shadow."""
    tile = blank_tile()
    for x in range(1, 9):
        tile[7][x] = rgba(LINE_HI)
        tile[8][x] = rgba(LINE_SHADE)
        tile[9][x] = rgba(LINE_SHADOW, 64)
    return tile


def make_vertical_dash():
    """Vertical version: 8px dash + 8px gap, 2px thick, shadow to the right."""
    tile = blank_tile()
    for y in range(1, 9):
        tile[y][7] = rgba(LINE_HI)
        tile[y][8] = rgba(LINE_SHADE)
        tile[y][9] = rgba(LINE_SHADOW, 64)
    return tile


ROAD_MARKERS = (
    lambda: make_horizontal_curb(top=True),   # 0 horizontal top curb
    make_horizontal_dash,                     # 1 horizontal dashed centre line
    lambda: make_horizontal_curb(top=False),  # 2 horizontal bottom curb
    lambda: make_vertical_curb(left=True),    # 3 vertical left curb
    make_vertical_dash,                       # 4 vertical dashed centre line
    lambda: make_vertical_curb(left=False),   # 5 vertical right curb
)


# ---------------------------------------------------------------------------
# Atlas assembly
# ---------------------------------------------------------------------------

def paste_tile(atlas, tile, col, row):
    img = Image.new('RGBA', (TILE, TILE))
    img.putdata([pixel for line in tile for pixel in line])
    atlas.paste(img, (col * TILE, row * TILE))


def build_atlas():
    base = build_base_tiles()
    atlas = Image.new('RGBA', (COLS * TILE, ROWS * TILE), (0, 0, 0, 0))

    # Rows 0..4: base tiles in cols 0..5; cols 6..15 stay transparent.
    for variant in range(VARIANT_COUNT):
        for mat in MATERIALS:
            paste_tile(atlas, base[mat][variant], mat, variant)

    # Rows 5..7: all 16 masks for grass, path and water overlays.
    for row, mat, renderer in OVERLAY_SPECS:
        for mask in range(COLS):
            paste_tile(atlas, renderer(mask, base[mat][0]), mask, row)

    # Row 8: road marking overlays in cols 0..5; cols 6..15 stay transparent.
    for col, maker in enumerate(ROAD_MARKERS):
        paste_tile(atlas, maker(), col, 8)
    return atlas, base


# ---------------------------------------------------------------------------
# Verification (Pillow only, no Godot)
# ---------------------------------------------------------------------------

QUADRANTS = {
    1: (0, 8, 0, 8),      # NW: x0, x1, y0, y1
    2: (8, 16, 0, 8),     # NE
    4: (0, 8, 8, 16),     # SW
    8: (8, 16, 8, 16),    # SE
}
CORNER_PIXELS = {1: (0, 0), 2: (15, 0), 4: (0, 15), 8: (15, 15)}
OVERLAY_BASE = {5: GRASS, 6: PATH, 7: WATER}


def verify_atlas(path=OUT):
    """Assert every layout contract the renderer relies on."""
    with Image.open(path) as im:
        assert im.format == 'PNG', f'expected PNG, got {im.format}'
        assert im.mode == 'RGBA', f'expected RGBA, got {im.mode}'
        atlas = im.copy()
    assert atlas.size == (COLS * TILE, ROWS * TILE), f'bad atlas size {atlas.size}'
    px = atlas.load()

    def tile_pixels(row, col):
        return [
            px[col * TILE + x, row * TILE + y]
            for y in range(TILE) for x in range(TILE)
        ]

    # --- Base rows 0..4 ---------------------------------------------------
    base_tiles = {}
    for row in range(5):
        for col in range(6):
            pixels = tile_pixels(row, col)
            assert all(p[3] == 255 for p in pixels), f'base tile r{row} c{col} is not fully opaque'
            base_tiles[(row, col)] = pixels
        for col in range(6, COLS):
            assert all(p == (0, 0, 0, 0) for p in tile_pixels(row, col)), \
                f'unused base cell r{row} c{col} is not transparent'

    # Alternates must genuinely differ from the canonical tile, yet stay opaque.
    for col in range(6):
        variants = [tuple(base_tiles[(row, col)]) for row in range(5)]
        assert len(set(variants)) == 5, f'material {col} has duplicate variants'

    # --- Overlay rows 5..7 ------------------------------------------------
    overlay_stats = {}
    for row, base_col in OVERLAY_BASE.items():
        semi_total = 0
        for mask in range(COLS):
            pixels = tile_pixels(row, mask)
            alpha = [p[3] for p in pixels]
            if mask == 0:
                assert all(a == 0 for a in alpha), f'overlay r{row} mask 0 is not fully transparent'
                continue
            if mask == 15:
                assert all(a == 255 for a in alpha), f'overlay r{row} mask 15 is not fully opaque'
                assert pixels == base_tiles[(0, base_col)], \
                    f'overlay r{row} mask 15 does not match its row-0 base tile'
                continue

            # Corner pixels: filled corners opaque, empty corners clear.
            for bit, (cx, cy) in CORNER_PIXELS.items():
                a = pixels[cy * TILE + cx][3]
                if mask & bit:
                    assert a == 255, f'overlay r{row} mask {mask}: filled corner {bit} not opaque'
                else:
                    assert a == 0, f'overlay r{row} mask {mask}: empty corner {bit} not clear'

            # Quadrant coverage: filled quadrants are solid at their outer
            # 2x2 corner and mostly opaque; clear quadrants are transparent at
            # their outer 2x2 corner and mostly transparent. The bowed contour
            # and its cast shadow may spill a few pixels across the quadrant
            # line, but never enough to turn a clear quadrant into a filled one.
            for bit, (x0, x1, y0, y1) in QUADRANTS.items():
                q_alpha = [px[px_x, px_y][3] for px_y in range(row * TILE + y0, row * TILE + y1)
                           for px_x in range(mask * TILE + x0, mask * TILE + x1)]
                outer_x = x0 if bit in (1, 4) else x1 - 2
                outer_y = y0 if bit in (1, 2) else y1 - 2
                outer_alpha = [px[mask * TILE + xx, row * TILE + yy][3]
                               for yy in range(outer_y, outer_y + 2)
                               for xx in range(outer_x, outer_x + 2)]
                opaque = sum(1 for a in q_alpha if a == 255)
                if mask & bit:
                    assert all(a == 255 for a in outer_alpha), \
                        f'overlay r{row} mask {mask}: filled corner {bit} is not solid'
                    assert opaque >= 32, \
                        f'overlay r{row} mask {mask}: filled quadrant {bit} has too little fill'
                else:
                    assert all(a == 0 for a in outer_alpha), \
                        f'overlay r{row} mask {mask}: clear corner {bit} is not clear'
                    assert opaque <= 16, \
                        f'overlay r{row} mask {mask}: too much fill leaked into quadrant {bit}'

            n_semi = sum(1 for a in alpha if 0 < a < 255)
            assert n_semi > 0, f'overlay r{row} mask {mask} is missing its soft shadow'
            semi_total += n_semi

            # Tile-edge crossing: when the two corners along an edge differ,
            # the contour must cross exactly at the midpoint (between px 7 and 8).
            top_fill = [px[mask * TILE + x, row * TILE + 0][3] == 255 for x in range(TILE)]
            bottom_fill = [px[mask * TILE + x, row * TILE + 15][3] == 255 for x in range(TILE)]
            left_fill = [px[mask * TILE + 0, row * TILE + y][3] == 255 for y in range(TILE)]
            right_fill = [px[mask * TILE + 15, row * TILE + y][3] == 255 for y in range(TILE)]
            edge_expectations = (
                ('top', top_fill, bool(mask & 1), bool(mask & 2)),
                ('bottom', bottom_fill, bool(mask & 4), bool(mask & 8)),
                ('left', left_fill, bool(mask & 1), bool(mask & 4)),
                ('right', right_fill, bool(mask & 2), bool(mask & 8)),
            )
            for name, fill, a_filled, b_filled in edge_expectations:
                if a_filled == b_filled:
                    assert all(v == a_filled for v in fill), \
                        f'overlay r{row} mask {mask}: {name} edge not uniformly filled/empty'
                else:
                    assert fill[:8] == [a_filled] * 8 and fill[8:] == [b_filled] * 8, \
                        f'overlay r{row} mask {mask}: {name} edge does not cross at midpoint'
        overlay_stats[row] = semi_total

    # --- Row 8: road markings --------------------------------------------
    for col in range(6, COLS):
        assert all(p == (0, 0, 0, 0) for p in tile_pixels(8, col)), \
            f'unused road-marking cell c{col} is not transparent'

    def road_alpha(col):
        return [[px[col * TILE + x, 8 * TILE + y][3] for x in range(TILE)] for y in range(TILE)]

    # 0: horizontal top curb along top of road (opaque 0..3, shadow 4..5, clear 6..15)
    a = road_alpha(0)
    assert all(a[y][x] == 255 for y in range(4) for x in range(TILE))
    assert all(a[4][x] == 92 and a[5][x] == 40 for x in range(TILE))
    assert all(a[y][x] == 0 for y in range(6, TILE) for x in range(TILE))

    # 2: horizontal bottom curb (shadow 10..11, opaque 12..15, clear 0..9)
    a = road_alpha(2)
    assert all(a[10][x] == 40 and a[11][x] == 92 for x in range(TILE))
    assert all(a[y][x] == 255 for y in range(12, TILE) for x in range(TILE))
    assert all(a[y][x] == 0 for y in range(0, 10) for x in range(TILE))

    # 3: vertical left curb (opaque 0..3, shadow 4..5, clear 6..15)
    a = road_alpha(3)
    assert all(a[y][x] == 255 for y in range(TILE) for x in range(4))
    assert all(a[y][4] == 92 and a[y][5] == 40 for y in range(TILE))
    assert all(a[y][x] == 0 for y in range(TILE) for x in range(6, TILE))

    # 5: vertical right curb (shadow 10..11, opaque 12..15, clear 0..9)
    a = road_alpha(5)
    assert all(a[y][x] == 40 and a[y][11] == 92 for y in range(TILE) for x in (10,))
    assert all(a[y][x] == 255 for y in range(TILE) for x in range(12, TILE))
    assert all(a[y][x] == 0 for y in range(TILE) for x in range(0, 10))

    # 1: horizontal dashed centre line, 8px dash + 8px gap, rows 7..8 + shadow 9
    a = road_alpha(1)
    for x in range(TILE):
        painted = 1 <= x <= 8
        assert a[7][x] == (255 if painted else 0)
        assert a[8][x] == (255 if painted else 0)
        assert a[9][x] == (64 if painted else 0)
        assert all(a[y][x] == 0 for y in (0, 1, 2, 3, 4, 5, 6, 10, 11, 12, 13, 14, 15))

    # 4: vertical dashed centre line, 8px dash + 8px gap, cols 7..8 + shadow 9
    a = road_alpha(4)
    for y in range(TILE):
        painted = 1 <= y <= 8
        assert a[y][7] == (255 if painted else 0)
        assert a[y][8] == (255 if painted else 0)
        assert a[y][9] == (64 if painted else 0)
        assert all(a[y][x] == 0 for x in (0, 1, 2, 3, 4, 5, 6, 10, 11, 12, 13, 14, 15))

    print(f'terrain.png: {atlas.size[0]}x{atlas.size[1]} {atlas.mode}, '
          f'{COLS} columns x {ROWS} rows of {TILE}px tiles')
    print('  rows 0..4: 6 base materials x 5 opaque variants; cols 6..15 clear')
    print('  rows 5..7: grass/path/water overlays, 16 masks each; '
          'mask 0 clear, mask 15 equals base; edge midpoints verified')
    print('  row 8: 6 road marking overlays; cols 6..15 clear')
    print('verification OK')


if __name__ == '__main__':
    atlas_img, _base = build_atlas()
    OUT.parent.mkdir(parents=True, exist_ok=True)
    atlas_img.save(OUT, format='PNG', optimize=False)
    verify_atlas(OUT)
