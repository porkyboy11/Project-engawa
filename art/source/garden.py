"""Original Project Engawa garden atlas (Pillow only, no third-party artwork).

Rebuild and verify:  python art/source/garden.py

Writes src/Game/assets/original/seaside/garden.png: a 4 x 7 atlas of 64 x 80 RGBA
cells (256 x 560 px). Every cell shares the foot pivot (32, 72) - the centre of the
16 px source tile an object stands on. All pixels are drawn 1:1, nothing is scaled up.

  row 0  four original deciduous tree variants: lush layered deep greens, sun-kissed
         crowns and a soft dappled cast shadow. Only the trunk tile is solid.
  row 1  four hydrangea bushes, about 36 x 23 px (purple, lavender, blue, twilight).
         Walk-through decoration.
  row 2  four wild grass tufts / flower scatter clusters. Walk-through decoration.
  rows 3..6  cedar fence: column = left + 2*right, row = 3 + up + 2*down.
             Row 3 preserves the original horizontal panels and brush icon.
"""
from pathlib import Path
import math
import random
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'src/Game/assets/original/seaside/garden.png'
COLS, ROWS, CW, CH = 4, 7, 64, 80
PIVOT = (32, 72)
TILE = 16


# --------------------------------------------------------------------------- helpers
def hx(s, a=255):
    s = s.lstrip('#')
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def clamp(v, lo=0.0, hi=1.0):
    return lo if v < lo else hi if v > hi else v


def lerp(a, b, t):
    return a + (b - a) * t


def smooth(t):
    t = clamp(t)
    return t * t * (3 - 2 * t)


def hash01(x, y, seed=0):
    """Deterministic 0..1 noise, used for dither and grain."""
    n = (x * 374761393 + y * 668265263 + seed * 2246822519) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return (n & 0xFFFF) / 65535.0


class Cell:
    """One 64 x 80 RGBA cell with pixel-exact drawing and alpha blending."""

    def __init__(self):
        self.img = Image.new('RGBA', (CW, CH), (0, 0, 0, 0))
        self.px = self.img.load()

    def get(self, x, y):
        return self.px[x, y]

    def opaque(self, x, y, c):
        if 0 <= x < CW and 0 <= y < CH:
            self.px[x, y] = c

    def over(self, x, y, c, a=255):
        """Source-over blend of colour c at alpha a onto the cell."""
        if not (0 <= x < CW and 0 <= y < CH):
            return
        sa = a / 255.0
        dr, dg, db, da = self.px[x, y]
        if da == 0:
            self.px[x, y] = (c[0], c[1], c[2], int(round(a)))
            return
        da_f = da / 255.0
        out_a = sa + da_f * (1 - sa)
        nr = (c[0] * sa + dr * da_f * (1 - sa)) / out_a
        ng = (c[1] * sa + dg * da_f * (1 - sa)) / out_a
        nb = (c[2] * sa + db * da_f * (1 - sa)) / out_a
        self.px[x, y] = (int(round(nr)), int(round(ng)), int(round(nb)), int(round(out_a * 255)))


def soft_ellipse(cell, cx, cy, rx, ry, colour, alpha, feather=0.5):
    """Soft-edged translucent ellipse. The outer `feather` of the radius fades out."""
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            d = math.hypot((x - cx) / rx, (y - cy) / ry)
            if d >= 1.0:
                continue
            k = smooth((1.0 - d) / feather)
            a = int(round(alpha * k))
            if a > 0:
                cell.over(x, y, colour, a)


def carve_ellipse(cell, cx, cy, rx, ry, keep, feather=0.6):
    """Thin out existing translucent pixels inside an ellipse (a dapple of light)."""
    for y in range(max(0, int(cy - ry) - 1), min(CH - 1, int(cy + ry) + 1) + 1):
        for x in range(max(0, int(cx - rx) - 1), min(CW - 1, int(cx + rx) + 1) + 1):
            d = math.hypot((x - cx) / rx, (y - cy) / ry)
            if d >= 1.0:
                continue
            r, g, b, a = cell.px[x, y]
            if a == 0:
                continue
            k = smooth((1.0 - d) / feather)
            cell.px[x, y] = (r, g, b, int(round(a * (1.0 - (1.0 - keep) * k))))


SHADOW = hx('#0e2229')       # cool blue-teal cast shadow
WARM_DAPPLE = hx('#ffd98a')  # warm sunlight leaking through the leaves


# --------------------------------------------------------------------------- foliage
FOLIAGE = [hx(c) for c in (
    '#12242a',  # 0 ink: deepest crevice
    '#1a3533',  # 1 deep teal shadow
    '#23463a',  # 2 shade
    '#2d5840',  # 3 pine
    '#3b6a45',  # 4 leaf
    '#4f7b43',  # 5 moss
    '#6c8a41',  # 6 olive (sunlit leaf)
    '#8d9c44',  # 7 lime
    '#b69a45',  # 8 warm olive-gold
    '#e0a850',  # 9 sun-kissed gold
    '#f7cf78',  # 10 bright gold
    '#fff0b6',  # 11 cream sparkle
)]
FOL_SET = set(FOLIAGE)
TEAL_DABS = (hx('#1f4d57'), hx('#2a5f66'), FOLIAGE[2])


def fol_band(v, warm=0.0):
    """Map a 0..1 light value to a foliage ramp index."""
    if v < 0.10:
        return 1
    if v < 0.24:
        return 2
    if v < 0.40:
        return 3
    if v < 0.56:
        return 4
    if v < 0.70:
        return 5
    if v < 0.82:
        return 6
    if v < 0.91 - 0.05 * warm:
        return 7
    if v < 0.950 - 0.10 * warm:
        return 8
    if v < 0.975 - 0.05 * warm:
        return 9
    return 10


def lobe_puffs(rng, n=7, ring=0.60, pr=0.40):
    """Scalloped leafy silhouette: a core circle plus puffs around the rim (unit space)."""
    puffs = [(0.0, 0.0, 0.58)]
    for i in range(n):
        ang = 2 * math.pi * i / n + rng.uniform(-0.22, 0.22)
        rr = ring + rng.uniform(-0.05, 0.05)
        puffs.append((math.cos(ang) * rr, math.sin(ang) * rr, pr + rng.uniform(-0.05, 0.04)))
    return puffs


def _best_puff(puffs, u, v):
    margin, best = -9.0, None
    for puff in puffs:
        m = puff[2] - math.hypot(u - puff[0], v - puff[1])
        if m > margin:
            margin, best = m, puff
    return margin, best


def paint_lobe(cell, cx, cy, rx, ry, rng, lum=0.0, warm=0.0, puffs=None, seed=0):
    """One leafy lobe: scalloped silhouette, top-left light, leaf dabs, deep crevice rim."""
    puffs = puffs or lobe_puffs(rng)
    x0, x1 = int(cx - rx * 1.18) - 2, int(cx + rx * 1.18) + 2
    y0, y1 = int(cy - ry * 1.18) - 2, int(cy + ry * 1.18) + 2
    inside = {}
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            u = (x - cx) / rx
            v = (y - cy) / ry
            margin, puff = _best_puff(puffs, u, v)
            if margin >= 0:
                inside[(x, y)] = (u, v, puff)
    if not inside:
        return
    # Crevice rim on the lower-right: separates this lobe from whatever sits behind it.
    for y in range(y0, y1 + 2):
        for x in range(x0, x1 + 2):
            if (x, y) in inside:
                continue
            if (x - 1, y) in inside or (x, y - 1) in inside or (x - 1, y - 1) in inside:
                cell.opaque(x, y, FOLIAGE[0])
    # Body: posterised light bands with chunky dither noise so band edges feel leafy.
    vals = {}
    for (x, y), (u, v, puff) in inside.items():
        d = 0.5 - 0.5 * (0.62 * u + 0.80 * v)
        pb = 0.11 * (-(puff[0] * 0.62 + puff[1] * 0.80))
        n = (hash01(x // 2, y // 2, seed + 7) - 0.5) * 0.08
        val = clamp(d + pb + lum + n)
        vals[(x, y)] = val
        cell.opaque(x, y, FOLIAGE[fol_band(val, warm)])
    keys = sorted(inside)
    area = len(inside)
    # Dark teal leaf patches in the body.
    cand = [k for k in keys if 0.34 <= vals[k] <= 0.82]
    rng.shuffle(cand)
    for (x, y) in cand[:max(1, area // 50)]:
        w, h = rng.choice([(2, 2), (3, 2), (2, 3), (3, 1), (2, 2)])
        col = rng.choice(TEAL_DABS)
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if (xx, yy) in inside and vals[(xx, yy)] > 0.36:
                    cell.opaque(xx, yy, col)
    # Lighter flecks so the shaded half still reads as leaves, not a flat wash.
    cand = [k for k in keys if 0.16 <= vals[k] <= 0.44]
    rng.shuffle(cand)
    for (x, y) in cand[:max(1, area // 58)]:
        w = rng.choice([2, 3])
        col = FOLIAGE[min(7, fol_band(vals[(x, y)] + 0.14, warm))]
        for xx in range(x, x + w):
            if (xx, y) in inside and vals[(xx, y)] < 0.52:
                cell.opaque(xx, y, col)
    # Little plus-shaped leaf dabs in the lit half.
    cand = [k for k in keys if 0.42 <= vals[k] <= 0.90]
    rng.shuffle(cand)
    want = max(1, area // 34)
    placed = []
    for (x, y) in cand:
        if want <= 0:
            break
        if any(abs(x - px) + abs(y - py) < 4 for px, py in placed):
            continue
        placed.append((x, y))
        want -= 1
        idx = min(10, fol_band(vals[(x, y)] + 0.18, warm) + (1 if warm > 0.18 else 0))
        col = FOLIAGE[idx]
        if warm < 0.18 and col in (FOLIAGE[9], FOLIAGE[10]):
            col = FOLIAGE[8]
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            k = (x + dx, y + dy)
            if k in inside and vals[k] > 0.28:
                cell.opaque(k[0], k[1], col)
    # Bright specks in the sunlit zone.
    cand = [k for k in keys if vals[k] >= 0.90 - 0.08 * warm]
    rng.shuffle(cand)
    for (x, y) in cand[:max(0, area // 85)]:
        col = FOLIAGE[11] if rng.random() < 0.4 else FOLIAGE[10]
        cell.opaque(x, y, col)
        if rng.random() < 0.5 and (x + 1, y) in inside:
            cell.opaque(x + 1, y, col)


def paint_sun_clump(cell, canopy, cx, cy, rx, ry, seed):
    """A sun-kissed golden clump clipped to the canopy silhouette, with loose petals."""
    for y in range(int(cy - ry) - 3, int(cy + ry) + 4):
        for x in range(int(cx - rx) - 3, int(cx + rx) + 4):
            if (x, y) not in canopy:
                continue
            d = math.hypot((x - cx) / rx, (y - cy) / ry)
            n = (hash01(x // 2, y // 2, seed) - 0.5) * 0.60
            q = d + n
            r = hash01(x, y, seed + 3)
            if q < 0.48:
                col = FOLIAGE[11] if r < 0.12 else FOLIAGE[10] if r < 0.56 else FOLIAGE[9] if r < 0.90 else FOLIAGE[8]
            elif q < 0.80:
                col = FOLIAGE[10] if r < 0.10 else FOLIAGE[9] if r < 0.72 else FOLIAGE[8]
            elif q < 1.02:
                col = FOLIAGE[8] if r < 0.72 else FOLIAGE[9]
            elif q < 1.25 and r < 0.20:
                col = FOLIAGE[9] if r < 0.09 else FOLIAGE[8]
            else:
                continue
            cell.opaque(x, y, col)


# --------------------------------------------------------------------------- trees
TRUNK = [hx(c) for c in (
    '#2b1b1e',  # 0 ink outline
    '#3f2528',  # 1 deep
    '#59322d',  # 2 dark bark
    '#774534',  # 3 mid bark
    '#965d3e',  # 4 light bark
    '#b7794d',  # 5 sunlit bark
    '#d79c68',  # 6 rim light
)]


def paint_limb(cell, knots, seed=0, top_shade=4, bark=True):
    """A trunk or branch. knots = [(y, centre_x, half_width), ...] from base to tip."""
    rng = random.Random(seed)
    top_y = int(knots[-1][0])
    bot_y = int(knots[0][0])
    for y in range(top_y, bot_y + 1):
        # interpolate centre and half width along the knots
        cx, hw = knots[0][1], knots[0][2]
        for a, b in zip(knots, knots[1:]):
            if b[0] <= y <= a[0]:
                t = 0.0 if a[0] == b[0] else (a[0] - y) / (a[0] - b[0])
                cx = lerp(a[1], b[1], t)
                hw = lerp(a[2], b[2], t)
                break
        xl, xr = int(round(cx - hw)), int(round(cx + hw))
        width = xr - xl + 1
        dark = clamp(1.0 - (y - top_y) / max(1.0, top_shade)) if top_shade else 0.0
        for x in range(xl, xr + 1):
            t = (x - xl) / max(1, width - 1)
            if t < 0.13 or t > 0.87:
                col = TRUNK[0]
            elif t < 0.34:
                col = TRUNK[5]
            elif t < 0.52:
                col = TRUNK[4]
            elif t < 0.72:
                col = TRUNK[3]
            elif t < 0.86:
                col = TRUNK[2]
            else:
                col = TRUNK[1]
            if dark > 0 and 0.13 <= t <= 0.87 and hash01(x, y, seed + 5) < dark * 0.85:
                idx = TRUNK.index(col)
                col = TRUNK[max(1, idx - 1)]
            cell.opaque(x, y, col)
        # bark ticks
        if bark and width >= 5:
            if hash01(y, 3, seed + 11) < 0.30:
                tx = xl + 1 + int(hash01(y, 7, seed + 13) * (width - 2) * 0.55)
                if tx <= xr - 1:
                    cell.opaque(tx, y, TRUNK[2])
                    if hash01(y, 9, seed + 17) < 0.5 and tx + 1 <= xr - 1:
                        cell.opaque(tx + 1, y, TRUNK[2])
            elif hash01(y, 5, seed + 19) < 0.16:
                tx = xl + 1
                cell.opaque(tx, y, TRUNK[6])
    # a small knot on wide trunks
    if bark and bot_y - top_y > 12:
        ky = int(lerp(top_y, bot_y, 0.55 + rng.uniform(-0.08, 0.08)))
        kx = int(round(lerp(knots[0][1], knots[-1][1], 0.45)))
        for dx, dy, c in ((-1, 0, TRUNK[1]), (0, 0, TRUNK[1]), (0, 1, TRUNK[2]), (1, 1, TRUNK[2]), (1, 0, TRUNK[2])):
            cell.opaque(kx + dx, ky + dy, c)


def tree_shadow(cell, cx, cy, rx, ry, dapples=()):
    """Layered soft cast shadow with carved dapples of warm sunlight."""
    soft_ellipse(cell, cx, cy, rx, ry, SHADOW, 64, feather=0.50)
    soft_ellipse(cell, cx - 0.5, cy + 0.2, rx * 0.80, ry * 0.82, SHADOW, 58, feather=0.62)
    soft_ellipse(cell, cx - 2.5, cy + 0.3, rx * 0.46, ry * 0.64, SHADOW, 66, feather=0.80)
    for (dx, dy, drx, dry, keep) in dapples:
        carve_ellipse(cell, dx, dy, drx, dry, keep, feather=0.55)
        soft_ellipse(cell, dx, dy, drx * 0.55, dry * 0.55, WARM_DAPPLE, 62, feather=0.95)


# (cx, cy, rx, ry, lum, warm) painted back to front.
TREES = [
    dict(
        name='maru - round camphor',
        seed=101,
        limbs=[
            dict(knots=[(75, 32.0, 5.8), (73, 32.0, 5.0), (69, 32.0, 4.4), (62, 31.8, 4.3), (54, 32.0, 4.0)], top_shade=5),
            dict(knots=[(63, 30.4, 2.2), (58, 28.2, 1.6), (55, 27.0, 1.3)], top_shade=0, bark=False, seed=1),
            dict(knots=[(63, 33.6, 2.2), (58, 35.8, 1.6), (55, 37.0, 1.3)], top_shade=0, bark=False, seed=2),
        ],
        lobes=[
            (32.0, 50.0, 12.0, 8.0, -0.22, 0.00),
            (19.0, 46.5, 11.5, 9.0, -0.13, 0.04),
            (45.0, 46.5, 11.5, 9.0, -0.15, 0.00),
            (12.5, 36.0, 10.0, 10.5, -0.03, 0.10),
            (51.0, 36.0, 10.0, 10.5, -0.08, 0.02),
            (43.0, 24.0, 12.5, 11.5, 0.03, 0.12),
            (21.0, 25.0, 12.5, 11.5, 0.07, 0.24),
            (32.5, 37.0, 13.0, 11.0, 0.00, 0.08),
            (32.0, 16.0, 13.5, 11.0, 0.06, 0.30),
        ],
        sun=[(25.5, 9.6, 5.6, 4.0), (15.2, 19.6, 3.8, 2.8), (38.6, 18.2, 3.4, 2.5)],
        shadow=(35.0, 72.8, 27.0, 5.1),
        dapples=[(42.0, 73.2, 3.2, 1.5, 0.16), (48.0, 71.9, 2.4, 1.2, 0.20), (52.0, 74.3, 2.8, 1.2, 0.20),
                 (38.0, 75.3, 2.2, 1.1, 0.24), (29.0, 75.4, 2.6, 1.2, 0.28), (23.0, 73.2, 2.2, 1.1, 0.24)],
    ),
    dict(
        name='nobori - tall forked camphor',
        seed=211,
        limbs=[
            dict(knots=[(75, 31.5, 5.6), (73, 31.6, 4.8), (69, 32.0, 4.2), (64, 32.6, 4.0), (59, 33.4, 3.6)], top_shade=4),
            dict(knots=[(66, 31.0, 2.4), (60, 27.5, 2.2), (54, 25.0, 1.5)], top_shade=0, bark=False, seed=3),
            dict(knots=[(65, 33.4, 2.4), (60, 37.5, 2.0), (54, 40.5, 1.5)], top_shade=0, bark=False, seed=4),
        ],
        lobes=[
            (25.0, 49.0, 11.0, 8.5, -0.20, 0.00),
            (41.0, 50.0, 11.0, 8.5, -0.22, 0.00),
            (18.5, 38.0, 10.5, 10.5, -0.04, 0.08),
            (49.5, 40.0, 9.5, 9.5, -0.10, 0.00),
            (34.0, 36.0, 12.5, 11.5, 0.00, 0.08),
            (23.5, 25.0, 12.0, 11.0, 0.06, 0.22),
            (46.5, 27.0, 11.5, 10.5, 0.02, 0.10),
            (35.0, 16.0, 12.5, 10.5, 0.07, 0.30),
        ],
        sun=[(28.6, 10.0, 5.2, 3.8), (17.6, 20.0, 3.6, 2.6), (41.6, 20.4, 3.2, 2.4)],
        shadow=(35.0, 72.8, 26.0, 5.0),
        dapples=[(41.0, 73.4, 3.0, 1.5, 0.16), (47.0, 72.0, 2.4, 1.2, 0.20), (51.0, 74.2, 2.6, 1.2, 0.20),
                 (37.0, 75.2, 2.2, 1.1, 0.24), (28.0, 75.4, 2.4, 1.2, 0.28), (22.0, 73.4, 2.2, 1.1, 0.24)],
    ),
    dict(
        name='kasa - broad spreading crown',
        seed=307,
        limbs=[
            dict(knots=[(75, 32.0, 6.6), (73, 32.0, 5.8), (69, 32.0, 5.0), (63, 32.0, 4.8), (55, 32.0, 4.4)], top_shade=5),
            dict(knots=[(64, 29.4, 2.6), (60, 26.8, 2.1), (57, 25.0, 1.5)], top_shade=0, bark=False, seed=5),
            dict(knots=[(64, 34.6, 2.6), (60, 37.2, 2.1), (57, 39.0, 1.5)], top_shade=0, bark=False, seed=6),
        ],
        lobes=[
            (33.0, 51.0, 13.5, 8.0, -0.22, 0.00),
            (17.0, 48.0, 10.5, 8.5, -0.16, 0.00),
            (48.0, 48.0, 10.5, 8.5, -0.18, 0.00),
            (11.5, 37.0, 9.5, 9.5, -0.04, 0.08),
            (52.0, 37.0, 9.5, 9.5, -0.09, 0.00),
            (24.5, 39.0, 12.5, 10.5, -0.01, 0.10),
            (43.5, 39.0, 12.5, 10.5, -0.04, 0.04),
            (21.0, 24.5, 12.5, 11.0, 0.06, 0.22),
            (43.5, 25.5, 12.0, 10.5, 0.03, 0.14),
            (32.0, 17.5, 11.5, 9.5, 0.08, 0.30),
        ],
        sun=[(25.4, 10.4, 5.4, 3.8), (14.6, 19.0, 3.8, 2.8), (37.6, 17.8, 3.2, 2.4), (6.8, 32.6, 3.0, 2.3)],
        shadow=(35.0, 72.8, 27.5, 5.2),
        dapples=[(43.0, 73.2, 3.2, 1.5, 0.16), (49.0, 71.8, 2.4, 1.2, 0.20), (53.0, 74.2, 2.6, 1.2, 0.20),
                 (39.0, 75.3, 2.2, 1.1, 0.24), (30.0, 75.4, 2.6, 1.2, 0.28), (23.0, 73.2, 2.2, 1.1, 0.24)],
    ),
    dict(
        name='yure - wind-leaning zelkova',
        seed=409,
        limbs=[
            dict(knots=[(75, 34.0, 5.2), (73, 34.0, 4.6), (69, 33.6, 4.2), (64, 32.8, 3.8), (59, 31.5, 3.4), (55, 30.6, 3.0)], top_shade=4),
            dict(knots=[(67, 33.4, 2.2), (63, 36.4, 1.9), (58, 39.2, 1.5)], top_shade=0, bark=False, seed=7),
            dict(knots=[(63, 31.0, 2.0), (59, 28.2, 1.7), (55, 26.4, 1.4)], top_shade=0, bark=False, seed=8),
        ],
        lobes=[
            (45.5, 48.5, 9.0, 7.0, -0.22, 0.00),
            (21.0, 47.5, 11.0, 8.5, -0.18, 0.00),
            (32.0, 51.0, 10.5, 7.0, -0.24, 0.00),
            (49.5, 38.5, 8.5, 8.0, -0.11, 0.04),
            (13.5, 37.5, 9.5, 9.5, -0.03, 0.14),
            (31.5, 38.0, 12.0, 10.5, -0.01, 0.08),
            (44.0, 27.5, 10.0, 9.0, 0.02, 0.12),
            (19.5, 24.5, 12.0, 11.0, 0.07, 0.24),
            (27.0, 14.5, 12.5, 10.5, 0.09, 0.34),
        ],
        sun=[(20.6, 8.2, 5.4, 3.8), (11.6, 19.4, 3.6, 2.6), (35.4, 17.4, 3.2, 2.4)],
        shadow=(37.0, 72.8, 26.5, 5.1),
        dapples=[(44.0, 73.2, 3.2, 1.5, 0.16), (50.0, 71.9, 2.4, 1.2, 0.20), (54.0, 74.3, 2.6, 1.2, 0.20),
                 (40.0, 75.3, 2.2, 1.1, 0.24), (31.0, 75.4, 2.6, 1.2, 0.28), (25.0, 73.3, 2.2, 1.1, 0.24)],
    ),
]


def build_tree(spec):
    cell = Cell()
    # 1. soft dappled cast shadow on the ground
    scx, scy, srx, sry = spec['shadow']
    tree_shadow(cell, scx, scy, srx, sry, spec['dapples'])
    # 2. trunk and branches (canopy lobes overlap their upper ends)
    for i, limb in enumerate(spec['limbs']):
        paint_limb(cell, limb['knots'], seed=spec['seed'] + i * 37, top_shade=limb.get('top_shade', 4), bark=limb.get('bark', True))
    # 3. canopy lobes, back to front
    for i, (cx, cy, rx, ry, lum, warm) in enumerate(spec['lobes']):
        puffs = lobe_puffs(random.Random(spec['seed'] * 31 + i * 17))
        paint_lobe(cell, cx, cy, rx, ry, random.Random(spec['seed'] * 7 + i), lum=lum, warm=warm,
                   puffs=puffs, seed=spec['seed'] + i * 13)
    # 4. sun-kissed golden clumps, clipped to the foliage already painted
    canopy = set()
    for y in range(CH):
        for x in range(CW):
            if cell.get(x, y) in FOL_SET:
                canopy.add((x, y))
    for j, (sx, sy, srx, sry) in enumerate(spec['sun']):
        paint_sun_clump(cell, canopy, sx, sy, srx, sry, spec['seed'] + 500 + j * 7)
    return cell


# --------------------------------------------------------------------------- hydrangeas
FLOWER = {
    'purple': dict(deep='#34285c', shadow='#53417f', base='#765cab', lit='#9479cb', hi='#bfa6ea', spec='#f3e6ff'),
    'lavender': dict(deep='#443463', shadow='#665392', base='#9179c6', lit='#b09adf', hi='#d6c5f5', spec='#fdf6ff'),
    'blue': dict(deep='#233462', shadow='#39538f', base='#5479c0', lit='#6f96da', hi='#a6c6f6', spec='#eef6ff'),
    'indigo': dict(deep='#2c2862', shadow='#464089', base='#685fb4', lit='#887dd4', hi='#b9b0f2', spec='#f4f0ff'),
    'lilac': dict(deep='#572e63', shadow='#86468c', base='#b86cc0', lit='#d68fdc', hi='#f3c9f4', spec='#fff4fc'),
}
FLOWER = {k: {n: hx(c) for n, c in v.items()} for k, v in FLOWER.items()}
FLOWER_SET = {c for pal in FLOWER.values() for c in pal.values()}

MOUND = [hx(c) for c in (
    '#0e1d2c',  # 0 rim
    '#132536',  # 1 deep
    '#1a3749',  # 2 base
    '#224659',  # 3 mid
    '#2c5769',  # 4 lit
    '#386863',  # 5 green
    '#4f7a5b',  # 6 moss
)]
MOUND_SET = set(MOUND)
TUFT = [hx('#6c8a41'), hx('#8d9c44'), hx('#b69a45'), hx('#e0a850')]


def head_puffs(rng, n=5):
    puffs = [(0.0, 0.0, 0.62)]
    for i in range(n):
        ang = 2 * math.pi * i / n + rng.uniform(-0.3, 0.3)
        rr = 0.52 + rng.uniform(-0.06, 0.06)
        puffs.append((math.cos(ang) * rr, math.sin(ang) * rr, 0.46 + rng.uniform(-0.05, 0.04)))
    return puffs


MOUND_LEAF = hx('#3f7268')


def paint_mound(cell, ellipses, rng, seed=0):
    """Low mound of deep blue-green hydrangea leaves under the flower heads."""
    inside = {}
    for y in range(48, 78):
        for x in range(6, 58):
            for (cx, cy, rx, ry) in ellipses:
                u, v = (x - cx) / rx, (y - cy) / ry
                if u * u + v * v <= 1.0:
                    inside[(x, y)] = True
                    break
    # dark rim on the lower/right silhouette
    for y in range(48, 79):
        for x in range(6, 59):
            if (x, y) in inside:
                continue
            if (x - 1, y) in inside or (x, y - 1) in inside or (x - 1, y - 1) in inside:
                cell.opaque(x, y, MOUND[0])
    vals = {}
    for (x, y) in inside:
        u, v = (x - 32.0) / 17.5, (y - 66.6) / 6.6
        d = 0.5 - 0.5 * (0.42 * u + 0.91 * v)
        n = (hash01(x // 2, y // 2, seed + 3) - 0.5) * 0.10
        val = clamp(d + n)
        vals[(x, y)] = val
        if val < 0.15:
            col = MOUND[1]
        elif val < 0.34:
            col = MOUND[2]
        elif val < 0.54:
            col = MOUND[3]
        elif val < 0.72:
            col = MOUND[4]
        elif val < 0.86:
            col = MOUND[5]
        else:
            col = MOUND[6]
        cell.opaque(x, y, col)
    keys = sorted(inside)
    # dark leaf dabs low down
    cand = [k for k in keys if vals[k] < 0.52]
    rng.shuffle(cand)
    for (x, y) in cand[:len(keys) // 10]:
        w, h = rng.choice([(3, 2), (2, 2), (4, 1), (3, 1), (4, 2)])
        col = rng.choice([MOUND[1], MOUND[2], MOUND[2]])
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if (xx, yy) in inside and vals[(xx, yy)] < 0.60:
                    cell.opaque(xx, yy, col)
    # lit teal / green leaf dabs on the upper surface
    cand = [k for k in keys if 0.52 <= vals[k] <= 0.92]
    rng.shuffle(cand)
    for (x, y) in cand[:len(keys) // 9]:
        w, h = rng.choice([(3, 1), (2, 2), (3, 2), (4, 1), (2, 1)])
        col = rng.choice([MOUND[4], MOUND[5], MOUND_LEAF, MOUND_LEAF, MOUND[5]])
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if (xx, yy) in inside and vals[(xx, yy)] > 0.48:
                    cell.opaque(xx, yy, col)
    # small leaf-shaped highlights (little V dabs) for a leafy surface
    cand = [k for k in keys if 0.60 <= vals[k] <= 0.95]
    rng.shuffle(cand)
    for (x, y) in cand[:len(keys) // 16]:
        col = rng.choice([MOUND[5], MOUND_LEAF, hx('#5a8a5e')])
        for dx, dy in ((0, 0), (1, 0), (2, 0), (1, 1)):
            k = (x + dx, y + dy)
            if k in inside and vals[k] > 0.55:
                cell.opaque(k[0], k[1], col)
    return inside


TUFT_SHAPES = (
    ((0, 0, 3), (1, 0, 2), (0, 1, 2), (1, 1, 1), (2, 1, 1)),                 # warm bud
    ((0, 0, 2), (1, 0, 3), (2, 0, 2), (0, 1, 1), (1, 1, 2), (2, 1, 2), (3, 1, 1)),  # lit leaf
    ((0, 0, 3), (1, 0, 2), (2, 0, 1), (0, 1, 2), (1, 1, 1)),                 # little sprig
)


def paint_tuft(cell, x, y, shape, tuft_ramp):
    """A sunlit leaf tuft peeking between flower heads; never paints over blossoms."""
    for dx, dy, ci in TUFT_SHAPES[shape]:
        px, py = x + dx, y + dy
        cur = cell.get(px, py)
        if cur[3] == 0 or cur in MOUND_SET:
            cell.opaque(px, py, tuft_ramp[ci])


def paint_head(cell, cx, cy, rx, ry, pal, rng, seed=0, puffs=None):
    """One mophead flower dome: shaded violet ball with floret dabs and pale speculars."""
    puffs = puffs or head_puffs(rng)
    inside = {}
    for y in range(int(cy - ry * 1.2) - 1, int(cy + ry * 1.2) + 2):
        for x in range(int(cx - rx * 1.2) - 1, int(cx + rx * 1.2) + 2):
            u, v = (x - cx) / rx, (y - cy) / ry
            margin, puff = _best_puff(puffs, u, v)
            if margin >= 0:
                inside[(x, y)] = (u, v, puff)
    # deep rim on the lower-right, separating the head from the leaves and other heads
    for y in range(int(cy - ry * 1.2) - 2, int(cy + ry * 1.2) + 3):
        for x in range(int(cx - rx * 1.2) - 2, int(cx + rx * 1.2) + 3):
            if (x, y) in inside:
                continue
            if (x - 1, y) in inside or (x, y - 1) in inside or (x - 1, y - 1) in inside:
                cell.opaque(x, y, pal['deep'])
    vals = {}
    for (x, y), (u, v, puff) in inside.items():
        d = 0.5 - 0.5 * (0.55 * u + 0.83 * v)
        pb = 0.10 * (-(puff[0] * 0.55 + puff[1] * 0.83))
        n = (hash01(x // 2, y // 2, seed + 3) - 0.5) * 0.10
        val = clamp(d + pb + n)
        vals[(x, y)] = val
        if val < 0.20:
            col = pal['deep']
        elif val < 0.40:
            col = pal['shadow']
        elif val < 0.62:
            col = pal['base']
        elif val < 0.82:
            col = pal['lit']
        else:
            col = pal['hi']
        cell.opaque(x, y, col)
    keys = sorted(inside)
    # darker floret dabs in the shaded half (individual four-petal florets in shadow)
    cand = [k for k in keys if 0.12 <= vals[k] <= 0.58]
    rng.shuffle(cand)
    for (x, y) in cand[:max(2, len(keys) // 8)]:
        col = pal['deep'] if rng.random() < 0.42 else pal['shadow']
        for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
            k = (x + dx, y + dy)
            if k in inside and vals[k] < 0.68:
                cell.opaque(k[0], k[1], col)
    # mid-tone floret clusters: a little lighter than their surroundings
    cand = [k for k in keys if 0.40 <= vals[k] <= 0.74]
    rng.shuffle(cand)
    for (x, y) in cand[:max(2, len(keys) // 9)]:
        col = pal['lit'] if vals[(x, y)] < 0.60 else pal['hi']
        for dx, dy in ((0, 0), (1, 0), (0, 1)):
            k = (x + dx, y + dy)
            if k in inside and vals[k] > 0.34:
                cell.opaque(k[0], k[1], col)
    # pale single florets catching the light across the lit half
    cand = [k for k in keys if 0.62 <= vals[k] <= 0.95]
    rng.shuffle(cand)
    for (x, y) in cand[:max(3, len(keys) // 8)]:
        col = pal['spec'] if rng.random() < 0.40 else pal['hi']
        cell.opaque(x, y, col)
        if rng.random() < 0.55 and (x + 1, y) in inside:
            cell.opaque(x + 1, y, pal['hi'])
    # main pale specular near the upper-left
    sx, sy = int(round(cx - rx * 0.36)), int(round(cy - ry * 0.42))
    spec = []
    for dx in (0, 1, 2):
        if (sx + dx, sy) in inside:
            spec.append((sx + dx, sy))
    if (sx, sy - 1) in inside:
        spec.append((sx, sy - 1))
    for i, (x, y) in enumerate(spec):
        cell.opaque(x, y, pal['spec'] if i < 2 else pal['hi'])
    for dx, dy in ((1, 1), (2, 1)):
        if (sx + dx, sy + dy) in inside and rng.random() < 0.8:
            cell.opaque(sx + dx, sy + dy, pal['hi'])
    # second tiny glint
    gx, gy = int(round(cx - rx * 0.02)), int(round(cy - ry * 0.62))
    if (gx, gy) in inside:
        cell.opaque(gx, gy, pal['spec'])
        if (gx + 1, gy) in inside and rng.random() < 0.6:
            cell.opaque(gx + 1, gy, pal['hi'])


# Mound = main ellipse + side lobes + small bumps that scallop the leafy base.
# Centres sit half a pixel left of the pivot so the dark right-hand rim keeps the
# opaque silhouette centred on x = 32.
BUSHES = [
    dict(
        name='purple ajisai', seed=511,
        mound=[(31.5, 67.0, 17.4, 5.6), (21.8, 67.6, 8.3, 4.4), (40.2, 67.6, 8.1, 4.4),
               (21.0, 70.6, 4.2, 2.0), (31.5, 71.0, 4.8, 2.0), (41.6, 70.6, 4.2, 2.0)],
        heads=[(31.5, 57.2, 7.5, 6.5, 'purple'), (21.0, 60.4, 6.8, 5.7, 'purple'),
               (42.0, 60.6, 6.4, 5.5, 'purple'), (46.0, 64.4, 2.8, 2.6, 'purple'),
               (26.0, 63.4, 4.0, 3.4, 'purple')],
        tufts=[(36, 62, 1), (15, 64, 0), (47, 67, 2), (32, 66, 2)],
        shadow=(32.0, 73.6, 18.6, 3.2),
    ),
    dict(
        name='lavender ajisai', seed=613,
        mound=[(31.5, 67.2, 17.4, 5.4), (21.8, 67.6, 8.3, 4.4), (40.2, 67.6, 8.1, 4.4),
               (21.5, 70.6, 4.2, 2.0), (31.5, 71.0, 4.8, 2.0), (41.2, 70.6, 4.2, 2.0)],
        heads=[(23.0, 58.2, 7.5, 6.5, 'lavender'), (39.5, 57.2, 7.4, 6.5, 'lavender'),
               (16.8, 62.8, 3.0, 2.7, 'lavender'), (45.3, 63.0, 3.0, 2.7, 'lavender'),
               (31.5, 62.2, 5.2, 4.4, 'lavender')],
        tufts=[(29, 61, 2), (36, 64, 1), (46, 66, 2), (15, 66, 0)],
        shadow=(32.0, 73.6, 18.6, 3.2),
    ),
    dict(
        name='blue ajisai', seed=719,
        mound=[(31.5, 67.2, 17.2, 5.4), (21.8, 67.6, 8.1, 4.3), (40.2, 67.6, 8.1, 4.3),
               (21.5, 70.6, 4.2, 2.0), (31.5, 71.0, 4.6, 2.0), (41.2, 70.6, 4.2, 2.0)],
        heads=[(26.5, 55.8, 6.2, 5.6, 'blue'), (37.0, 56.2, 6.2, 5.5, 'blue'),
               (18.6, 60.0, 4.5, 4.1, 'blue'), (44.0, 60.2, 4.4, 4.1, 'blue'),
               (31.5, 61.8, 4.6, 3.8, 'blue')],
        tufts=[(32, 57, 2), (23, 63, 1), (41, 64, 0), (47, 66, 2), (15, 65, 0)],
        shadow=(32.0, 73.6, 18.6, 3.2),
    ),
    dict(
        name='twilight ajisai', seed=823,
        mound=[(31.5, 67.2, 17.4, 5.5), (21.8, 67.6, 8.4, 4.5), (40.2, 67.6, 8.1, 4.5),
               (21.5, 70.6, 4.2, 2.0), (31.5, 71.0, 4.8, 2.0), (41.2, 70.6, 4.2, 2.0)],
        heads=[(20.8, 59.0, 6.2, 5.8, 'indigo'), (31.2, 56.0, 6.7, 6.5, 'indigo'),
               (42.2, 59.6, 6.4, 6.0, 'lilac'), (18.2, 64.2, 4.2, 3.4, 'lilac'),
               (27.2, 63.8, 3.6, 3.2, 'indigo'), (46.2, 64.4, 2.4, 2.4, 'lilac')],
        tufts=[(37, 63, 1), (15, 65, 0), (47, 67, 2), (31, 66, 2)],
        shadow=(32.0, 73.6, 18.6, 3.2),
    ),
]
TUFT_RAMPS = {
    'green': [hx('#356645'), hx('#4a7742'), hx('#6c8a41'), hx('#8d9c44')],
    'warm': [hx('#3d6c44'), hx('#5f8250'), hx('#8d9c44'), hx('#d9a14e')],
}


def build_bush(spec):
    cell = Cell()
    rng = random.Random(spec['seed'])
    scx, scy, srx, sry = spec['shadow']
    soft_ellipse(cell, scx, scy, srx, sry, SHADOW, 96, feather=0.55)
    soft_ellipse(cell, scx, scy - 0.4, srx * 0.68, sry * 0.72, SHADOW, 76, feather=0.75)
    paint_mound(cell, spec['mound'], rng, seed=spec['seed'])
    for i, (cx, cy, rx, ry, kind) in enumerate(spec['heads']):
        puffs = head_puffs(random.Random(spec['seed'] * 5 + i * 23))
        paint_head(cell, cx, cy, rx, ry, FLOWER[kind], random.Random(spec['seed'] * 3 + i), seed=spec['seed'] + i * 11, puffs=puffs)
    for j, (tx, ty, shape) in enumerate(spec['tufts']):
        paint_tuft(cell, tx, ty, shape, TUFT_RAMPS['warm' if j == 0 else 'green'])
    return cell


# --------------------------------------------------------------------------- grasses
GRASS_RAMPS = {
    'deep': ['#1f4038', '#295240', '#356645'],
    'mid': ['#274c39', '#356341', '#4a7843', '#648841'],
    'lit': ['#33573b', '#4a7742', '#6f8e43', '#97a047'],
    'gold': ['#4a6a3c', '#7c8a40', '#b69a45', '#e0b25a'],
    'dry': ['#6b6a3a', '#9a8a42', '#c99a4a', '#edc172'],
    'pale': ['#3d6642', '#6f8e43', '#a8a04a', '#e6cf82'],
}
GRASS_RAMPS = {k: [hx(c) for c in v] for k, v in GRASS_RAMPS.items()}


def paint_blade(cell, x0, base_y, x1, tip_y, bend, ramp, thick=False):
    """A single curved grass blade: darker at the root, lit at the tip. `thick` adds a 2nd px."""
    h = base_y - tip_y
    if h <= 0:
        return
    cx, cy = x0 + bend, (base_y + tip_y) / 2.0 + 0.5
    prev = None
    for y in range(tip_y, base_y + 1):
        t = (base_y - y) / h
        x = int(round((1 - t) ** 2 * x0 + 2 * (1 - t) * t * cx + t ** 2 * x1))
        ci = min(len(ramp) - 1, int(t * len(ramp) * 0.999))
        col = ramp[ci]
        cell.opaque(x, y, col)
        if prev is not None and abs(x - prev) > 1:
            lo, hi = sorted((x, prev))
            for xx in range(lo + 1, hi):
                cell.opaque(xx, y, col)
        if thick and t < 0.82:
            cell.opaque(x + 1, y, ramp[max(0, ci - 1)])
        prev = x


def paint_stem(cell, x0, base_y, x1, tip_y, bend, col, col_tip=None):
    h = base_y - tip_y
    if h <= 0:
        return
    cx = x0 + bend
    for y in range(tip_y, base_y + 1):
        t = (base_y - y) / h
        x = int(round((1 - t) ** 2 * x0 + 2 * (1 - t) * t * cx + t ** 2 * x1))
        cell.opaque(x, y, col_tip if (col_tip and t > 0.72) else col)


WHITE, CREAM, WARM = hx('#fff8e4'), hx('#f4dfb6'), hx('#e6bd82')
GOLD_HI, GOLD_MID, GOLD_LO = hx('#f8d88c'), hx('#e6b158'), hx('#c38c42')
PEACH_HI, PEACH_MID, PEACH_LO = hx('#ffd2a6'), hx('#f4a878'), hx('#d9825e')
LILAC_HI, LILAC_MID, LILAC_LO = hx('#f3e0ff'), hx('#d3b6f0'), hx('#a98bda')
STEM, STEM_LIT = hx('#3f6a44'), hx('#6f8e48')


def blossom(cell, x, y, kind):
    """Tiny wildflower heads. (x, y) is the centre/top of the blossom."""
    if kind == 'star':      # 3x3 white star with a golden eye
        cell.opaque(x, y - 1, WHITE)
        cell.opaque(x - 1, y, WHITE)
        cell.opaque(x, y, GOLD_HI)
        cell.opaque(x + 1, y, WHITE)
        cell.opaque(x, y + 1, CREAM)
    elif kind == 'bud':     # 2x2 cream bud
        cell.opaque(x, y, WHITE)
        cell.opaque(x + 1, y, CREAM)
        cell.opaque(x, y + 1, CREAM)
        cell.opaque(x + 1, y + 1, WARM)
    elif kind == 'gold':    # 2x3 golden seed puff
        cell.opaque(x, y, GOLD_HI)
        cell.opaque(x + 1, y, GOLD_MID)
        cell.opaque(x, y + 1, GOLD_MID)
        cell.opaque(x + 1, y + 1, GOLD_LO)
        cell.opaque(x, y + 2, GOLD_LO)
    elif kind == 'golddot':  # 2x2 golden dot
        cell.opaque(x, y, GOLD_HI)
        cell.opaque(x + 1, y, GOLD_MID)
        cell.opaque(x, y + 1, GOLD_MID)
        cell.opaque(x + 1, y + 1, GOLD_LO)
    elif kind == 'peach':   # 2x2 warm peach puff
        cell.opaque(x, y, PEACH_HI)
        cell.opaque(x + 1, y, PEACH_MID)
        cell.opaque(x, y + 1, PEACH_MID)
        cell.opaque(x + 1, y + 1, PEACH_LO)
    elif kind == 'lilac':   # 2x2 lilac dot
        cell.opaque(x, y, LILAC_HI)
        cell.opaque(x + 1, y, LILAC_MID)
        cell.opaque(x, y + 1, LILAC_MID)
        cell.opaque(x + 1, y + 1, LILAC_LO)
    elif kind == 'foxtail':  # 2x5 feathery golden spike
        rows = [(GOLD_HI, GOLD_MID), (GOLD_HI, GOLD_MID), (GOLD_MID, GOLD_LO), (GOLD_MID, GOLD_LO), (GOLD_LO, STEM_LIT)]
        for i, (a, b) in enumerate(rows):
            cell.opaque(x, y + i, a)
            cell.opaque(x + 1, y + i, b)


def clover(cell, x, y, rng):
    """A little three-leaf clover rosette."""
    cols = [hx('#4a7742'), hx('#6f8e43'), hx('#8d9c44')]
    for dx, dy, c in ((-1, 0, 1), (0, 0, 2), (1, 0, 0), (0, -1, 2), (0, 1, 0)):
        cell.opaque(x + dx, y + dy, cols[c])
        cell.opaque(x + dx + 1, y + dy, cols[max(0, c - 1)]) if dx == -1 else None
    cell.opaque(x, y, cols[2])


GRASSES = [
    dict(
        name='foxtail tuft with white stars', seed=911, base=73,
        shadow=(32.0, 73.3, 11.5, 2.0),
        blades=[
            (29, 73, 22, 57, -4, 'deep'), (35, 73, 42, 56, 4, 'deep'), (31, 73, 27, 55, -2, 'deep'),
            (33, 73, 38, 54, 3, 'mid', True), (28, 73, 21, 62, -3, 'mid'),
        ],
        stems=[(27, 58, -2, 'star', 32, 61), (37, 56, 2, 'star', 35, 60), (42, 62, 2, 'bud', 36, 65)],
        puffs=[(31, 55, 'foxtail'), (38, 54, 'foxtail'), (22, 58, 'foxtail')],
        dots=[(26, 70, 'golddot'), (40, 70, 'golddot')],
        clovers=[],
    ),
    dict(
        name='leafy fan with cream blossoms', seed=1013, base=73,
        shadow=(32.0, 73.3, 11.5, 2.0),
        blades=[
            (28, 73, 20, 64, -4, 'deep'), (36, 73, 44, 63, 4, 'deep'), (32, 73, 29, 62, -2, 'deep'),
            (31, 73, 24, 65, -3, 'mid', True), (34, 73, 41, 64, 3, 'mid'), (33, 73, 33, 60, -1, 'mid'),
            (29, 73, 22, 67, -2, 'lit'), (36, 73, 43, 68, 2, 'lit'), (33, 73, 36, 66, 1, 'lit', True),
            (31, 73, 27, 68, -1, 'pale'), (35, 73, 40, 69, 2, 'pale'),
        ],
        stems=[(24, 64, -2, 'star', 30, 67), (31, 61, -1, 'bud', 32, 64), (40, 63, 2, 'star', 35, 66),
               (35, 65, 1, 'bud', 33, 68), (21, 67, -2, 'bud', 28, 69), (43, 67, 2, 'star', 36, 69)],
        puffs=[],
        dots=[(26, 69, 'golddot'), (39, 70, 'golddot'), (45, 70, 'peach')],
        clovers=[(23, 70), (41, 69), (31, 70)],
    ),
    dict(
        name='warm seed scatter', seed=1117, base=73,
        shadow=(32.0, 73.3, 11.5, 2.0),
        blades=[
            (29, 73, 22, 60, -4, 'deep'), (36, 73, 43, 59, 4, 'deep'), (32, 73, 28, 61, -2, 'mid'),
            (31, 73, 24, 63, -2, 'mid', True), (35, 73, 41, 62, 3, 'mid'), (33, 73, 36, 58, 1, 'lit', True),
            (30, 73, 23, 66, -2, 'lit'), (37, 73, 44, 65, 2, 'lit'), (32, 73, 30, 64, -1, 'gold'),
            (36, 73, 42, 57, 2, 'dry'), (28, 73, 21, 64, -2, 'dry'),
        ],
        stems=[(26, 62, -2, 'gold', 31, 65), (40, 60, 2, 'peach', 35, 63), (33, 64, 0, 'peach', 33, 67),
               (22, 66, -2, 'star', 29, 68), (44, 63, 2, 'golddot', 36, 66), (38, 67, 1, 'peach', 34, 69)],
        puffs=[(42, 54, 'foxtail')],
        dots=[(25, 69, 'golddot'), (30, 70, 'golddot'), (43, 69, 'golddot'), (20, 70, 'peach'),
              (35, 71, 'golddot')],
        clovers=[(26, 68), (39, 67)],
    ),
    dict(
        name='dainty sprigs and clover', seed=1219, base=73,
        shadow=(32.0, 73.3, 10.0, 1.9),
        blades=[
            (30, 73, 25, 65, -3, 'deep'), (34, 73, 40, 65, 3, 'deep'), (32, 73, 31, 64, 0, 'mid', True),
            (29, 73, 24, 68, -2, 'mid'), (35, 73, 41, 67, 2, 'mid'), (31, 73, 27, 69, -1, 'lit'),
            (34, 73, 38, 68, 2, 'lit'), (33, 73, 35, 66, 1, 'pale'), (28, 73, 23, 70, -1, 'pale'),
        ],
        stems=[(29, 58, -2, 'lilac', 31, 65), (36, 60, 2, 'star', 34, 65), (24, 64, -2, 'bud', 30, 68),
               (40, 64, 2, 'lilac', 35, 68), (32, 62, 0, 'star', 32, 67)],
        puffs=[],
        dots=[(22, 68, 'lilac'), (42, 70, 'golddot'), (28, 71, 'golddot'), (37, 71, 'peach')],
        clovers=[(27, 69), (38, 69), (44, 67)],
    ),
]


def build_grass(spec):
    cell = Cell()
    rng = random.Random(spec['seed'])
    scx, scy, srx, sry = spec['shadow']
    soft_ellipse(cell, scx, scy, srx, sry, SHADOW, 58, feather=0.7)
    base = spec['base']
    # back-to-front blades (the list is authored in paint order)
    for blade in spec['blades']:
        x0, by, x1, tip_y, bend, ramp = blade[:6]
        paint_blade(cell, x0, by, x1, tip_y, bend, GRASS_RAMPS[ramp], thick=len(blade) > 6 and blade[6])
    # a few root pixels to anchor the tuft
    for x in range(26, 39):
        if hash01(x, base, spec['seed']) < 0.72:
            cell.opaque(x, base, GRASS_RAMPS['deep'][0])
    for (x, y, bend, kind, sx, sy) in spec['stems']:
        paint_stem(cell, sx, base, x, y + 1, bend, STEM, STEM_LIT)
        blossom(cell, x, y, kind)
    for (x, y, kind) in spec['puffs']:
        blossom(cell, x, y, kind)
        # short stalk under a foxtail so it does not float
        paint_stem(cell, x + 1, base, x, y + 5, 0, STEM, STEM_LIT)
    for (x, y, kind) in spec['dots']:
        blossom(cell, x, y, kind)
    for (x, y) in spec['clovers']:
        clover(cell, x, y, rng)
    return cell


# --------------------------------------------------------------------------- cedar fence
CEDAR = [hx(c) for c in (
    '#33201d',  # 0 ink / outline
    '#4d2c25',  # 1 deep shadow
    '#6b3d2c',  # 2 dark cedar
    '#8e5435',  # 3 mid cedar
    '#b3744a',  # 4 light cedar
    '#d3965f',  # 5 sunlit cedar
    '#efc48a',  # 6 top-edge highlight
)]
FENCE_SHADOW = hx('#10222a')
FENCE_X = 24          # left edge of the 16 px fence column inside the cell
PICKET_OFFSETS = (1, 9)   # 4 px pickets; 8 px pitch so cells tile without a seam


def _make_picket(seed):
    """4 px wide pointed picket, rows 55..73, offsets 0..3 from its own left edge."""
    rng = random.Random(seed)
    rows = {55: {1: CEDAR[6], 2: CEDAR[5]}, 56: {0: CEDAR[0], 1: CEDAR[6], 2: CEDAR[4], 3: CEDAR[0]}}
    for y in range(57, 74):
        if y == 73:
            a, b = CEDAR[3], CEDAR[2]
        else:
            r = rng.random()
            a = CEDAR[4] if r < 0.28 else CEDAR[5]
            b = CEDAR[3] if r < 0.22 else CEDAR[4]
        rows[y] = {0: CEDAR[0], 1: a, 2: b, 3: CEDAR[0]}
    for _ in range(3):          # wood grain ticks
        y = rng.randrange(58, 71)
        rows[y][rng.choice((1, 2))] = CEDAR[2]
    for _ in range(2):          # bright flecks
        y = rng.randrange(57, 70)
        rows[y][1] = CEDAR[6]
    return rows


def _make_post(seed):
    """5 px wide cedar post, rows 52..75, offsets 0..4 from its own left edge."""
    rng = random.Random(seed)
    rows = {
        52: [CEDAR[0], CEDAR[6], CEDAR[6], CEDAR[5], CEDAR[0]],   # cap
        53: [CEDAR[0], CEDAR[6], CEDAR[5], CEDAR[4], CEDAR[0]],
        54: [CEDAR[0], CEDAR[2], CEDAR[2], CEDAR[1], CEDAR[0]],   # shadow under the cap
        74: [CEDAR[0], CEDAR[3], CEDAR[2], CEDAR[2], CEDAR[0]],
        75: [CEDAR[0], CEDAR[2], CEDAR[1], CEDAR[1], CEDAR[0]],
    }
    for y in range(55, 74):
        r = rng.random()
        a = CEDAR[4] if r < 0.22 else CEDAR[5]
        b = CEDAR[3] if r < 0.25 else CEDAR[4]
        c = CEDAR[2] if r < 0.22 else CEDAR[3]
        rows[y] = [CEDAR[0], a, b, c, CEDAR[0]]
    for _ in range(4):          # grain ticks
        y = rng.randrange(56, 72)
        col = rng.choice((1, 2, 3))
        rows[y][col] = CEDAR[1] if col == 3 else CEDAR[2]
    for _ in range(2):          # bright flecks on the lit face
        y = rng.randrange(56, 70)
        rows[y][1] = CEDAR[6]
    return rows


PICKETS = {ox: _make_picket(700 + ox) for ox in PICKET_OFFSETS}
POSTS = {'left': _make_post(801), 'right': _make_post(802)}
RAIL_ROWS = {59: CEDAR[5], 60: CEDAR[4], 61: CEDAR[2], 67: CEDAR[4], 68: CEDAR[3], 69: CEDAR[2]}
FENCE_COLS = (
    ('isolated', True, True),
    ('joins left', False, True),
    ('joins right', True, False),
    ('joins both', False, False),
)


def build_panel(col):
    cell = Cell()
    name, left_post, right_post = FENCE_COLS[col]
    # soft ground shadow: identical across through sides so runs join invisibly,
    # tapering away at finished ends
    for x in range(FENCE_X, FENCE_X + 16):
        ox = x - FENCE_X
        cell.over(x, 75, FENCE_SHADOW, 92)
        cell.over(x, 76, FENCE_SHADOW, 74)
        if not ((left_post and ox == 0) or (right_post and ox == 15)):
            cell.over(x, 77, FENCE_SHADOW, 42)
            if not ((left_post and ox == 1) or (right_post and ox == 14)):
                cell.over(x, 78, FENCE_SHADOW, 18)
    # two horizontal rails across the full 16 px width, behind pickets and posts
    for y, base_col in RAIL_ROWS.items():
        for ox in range(16):
            c = base_col
            h = hash01(ox, y, 21)
            if y == 59 and h < 0.10:
                c = CEDAR[6]
            elif y in (60, 68) and h < 0.16:
                c = CEDAR[2]
            cell.opaque(FENCE_X + ox, y, c)
    # through pickets: identical pixels in every cell that shows them
    for ox in PICKET_OFFSETS:
        if (ox == 1 and left_post) or (ox == 9 and right_post):
            continue
        for y, cols in PICKETS[ox].items():
            for dx, c in cols.items():
                cell.opaque(FENCE_X + ox + dx, y, c)
    # isolated piece: one picket fills the panel between its two posts
    if left_post and right_post:
        for y, cols in PICKETS[9].items():
            for dx, c in cols.items():
                cell.opaque(FENCE_X + 6 + dx, y, c)
    # finished ends carry a post in front
    if left_post:
        for y, cols in POSTS['left'].items():
            for dx, c in enumerate(cols):
                cell.opaque(FENCE_X + dx, y, c)
    if right_post:
        for y, cols in POSTS['right'].items():
            for dx, c in enumerate(cols):
                cell.opaque(FENCE_X + 11 + dx, y, c)
    return cell


def build_fence(mask):
    """Side-on rails recede up the screen. The front tile overlaps the back
    tile, just as the upright posts overlap the horizontal rails."""
    if mask < 4:
        return build_panel(mask)
    cell = Cell()
    left, right, north, south = (mask & bit for bit in (1, 2, 4, 8))
    # Half a front-facing panel on each connected side of a corner post.
    panel = build_panel(3).img
    for arm, x in ((left, 24), (right, 32)):
        if arm:
            cell.img.paste(panel.crop((x, 0, x + 8, CH)), (x, 0))

    def stripe(y, pattern):
        # Seven pixels across: bright top grain to the left, dark return to
        # the right. A dot leaves the underlying rail or picket untouched.
        for i, tone in enumerate(pattern):
            if tone != '.':
                cell.opaque(28 + i, y, CEDAR[int(tone)])

    # Each half-span shows one foreshortened picket and the top of the rail.
    # The seam halfway between posts is at y=48 (y=64 in the tile behind).
    for y in range(64 if north else 72, 79 if south else 77):
        for x, alpha in [(28, 46), (34, 96), (35, 66), (36, 27)]:
            cell.over(x, y, FENCE_SHADOW, alpha)
    if north:
        for y in range(48, 74):
            stripe(y, '.05320.' if y < 56 else '.04210.')
        stripe(48, '.06540.')
        stripe(49, '.04320.')
        stripe(50, '.02110.')
    if mask == 12:  # an unbroken run, seen along its narrow edge
        for y in range(51, 64):
            stripe(y, '.05320.')
        stripe(54, '.04210.')
        stripe(55, '.06430.')
        stripe(56, '.06540.')
        stripe(57, '.04320.')
        stripe(58, '.02110.')
    else:
        for y, tones in POSTS['left'].items():
            for dx, colour in enumerate(tones):
                cell.opaque(29 + dx, y, colour)
        stripe(51, '.00000.')
        stripe(52, '0666550')
        stripe(53, '0655540')
        stripe(54, '0433320')
        stripe(55, '.01110.')
        stripe(59, '..61...')
        stripe(67, '..41...')
    if south:
        for y in range(59, 64):
            stripe(y, '.05320.')
        stripe(62, '.04210.')
        stripe(63, '.06430.')
    return cell


# --------------------------------------------------------------------------- sheet
def build_sheet():
    cells = [build_tree(t) for t in TREES] + [build_bush(b) for b in BUSHES] + \
            [build_grass(g) for g in GRASSES] + [build_fence(mask) for mask in range(16)]
    sheet = Image.new('RGBA', (COLS * CW, ROWS * CH), (0, 0, 0, 0))
    for i, cell in enumerate(cells):
        sheet.paste(cell.img, ((i % COLS) * CW, (i // COLS) * CH))
    return sheet


def generate():
    OUT.parent.mkdir(parents=True, exist_ok=True)
    sheet = build_sheet()
    sheet.save(OUT)
    print(f'wrote {OUT} ({sheet.width}x{sheet.height})')


# --------------------------------------------------------------------------- verify
def _cell(sheet, col, row):
    return sheet.crop((col * CW, row * CH, (col + 1) * CW, (row + 1) * CH))


def _bbox(cell, mode):
    a = cell.getchannel('A')
    if mode == 'opaque':
        mask = a.point(lambda v: 255 if v == 255 else 0)
    elif mode == 'visible':
        mask = a.point(lambda v: 255 if v > 0 else 0)
    else:  # translucent
        mask = a.point(lambda v: 255 if 0 < v < 255 else 0)
    return mask.getbbox()


def _count(cell, pred):
    px = cell.load()
    return sum(1 for y in range(cell.height) for x in range(cell.width) if pred(px[x, y]))


def _diff(a, b):
    pa, pb = a.load(), b.load()
    return sum(1 for y in range(CH) for x in range(CW) if pa[x, y] != pb[x, y])


def _cols_equal(a, b, x0, x1):
    pa, pb = a.load(), b.load()
    return all(pa[x, y] == pb[x, y] for x in range(x0, x1 + 1) for y in range(CH))


def verify(sheet=None):
    if sheet is None:
        with Image.open(OUT) as im:
            sheet = im.convert('RGBA')
    failures = []

    def check(ok, msg):
        if not ok:
            failures.append(msg)
        return ok

    check(sheet.size == (COLS * CW, ROWS * CH), f'sheet size {sheet.size}')
    check(sheet.mode == 'RGBA', f'sheet mode {sheet.mode}')
    cells = {(c, r): _cell(sheet, c, r) for r in range(ROWS) for c in range(COLS)}

    # Every cell keeps a 1 px transparent border so neighbours never bleed.
    for (c, r), cell in cells.items():
        a = cell.getchannel('A').load()
        border = [a[x, 0] for x in range(CW)] + [a[x, CH - 1] for x in range(CW)] + \
                 [a[0, y] for y in range(CH)] + [a[CW - 1, y] for y in range(CH)]
        check(max(border) == 0, f'cell ({c},{r}) touches its border')

    # ---- row 0: trees
    print('row 0 - trees')
    trees = [cells[(c, 0)] for c in range(COLS)]
    for c, cell in enumerate(trees):
        opq = _bbox(cell, 'opaque')
        vis = _bbox(cell, 'visible')
        px = cell.load()
        sun = _count(cell, lambda p: p[3] == 255 and p[:3] in {FOLIAGE[i][:3] for i in (9, 10, 11)})
        deep = _count(cell, lambda p: p[3] == 255 and p[:3] in {FOLIAGE[i][:3] for i in (1, 2, 3, 4)})
        shadow = _count(cell, lambda p: 0 < p[3] < 255)
        ground_outside = sum(1 for y in range(64, CH) for x in range(CW)
                             if px[x, y][3] == 255 and not (PIVOT[0] - 8 <= x < PIVOT[0] + 8))
        trunk = sum(1 for y in range(64, 76) for x in range(PIVOT[0] - 8, PIVOT[0] + 8) if px[x, y][3] == 255)
        check(opq[1] <= 10, f'tree {c}: crown top too low ({opq[1]})')
        check(opq[3] >= 74, f'tree {c}: trunk does not reach the ground ({opq[3]})')
        check(opq[2] - opq[0] >= 50, f'tree {c}: crown too narrow ({opq[2] - opq[0]})')
        check(ground_outside == 0, f'tree {c}: {ground_outside} opaque pixels outside the trunk tile in rows 64+')
        check(trunk >= 40, f'tree {c}: trunk tile has only {trunk} opaque pixels')
        check(sun >= 60, f'tree {c}: only {sun} sun-kissed pixels')
        check(deep >= 600, f'tree {c}: only {deep} deep-green pixels')
        check(shadow >= 150, f'tree {c}: cast shadow missing ({shadow} translucent pixels)')
        shadow_rows = _bbox(cell, 'translucent')
        check(shadow_rows[1] >= 64, f'tree {c}: translucent pixels above the ground ({shadow_rows})')
        print(f'  tree {c}: opaque={opq} visible={vis} trunk_px={trunk} sun_px={sun} deep_px={deep} shadow_px={shadow}')
    for i in range(COLS):
        for j in range(i + 1, COLS):
            check(_diff(trees[i], trees[j]) > 400, f'trees {i} and {j} are too similar')

    # ---- row 1: hydrangeas
    print('row 1 - hydrangeas')
    bushes = [cells[(c, 1)] for c in range(COLS)]
    stats = []
    for c, cell in enumerate(bushes):
        opq = _bbox(cell, 'opaque')
        vis = _bbox(cell, 'visible')
        w, h = opq[2] - opq[0], opq[3] - opq[1]
        cx = (opq[0] + opq[2]) / 2.0   # bounding-box centre in pixel-edge coordinates
        shadow = _count(cell, lambda p: 0 < p[3] < 255)
        px = cell.load()
        # flower pixels = opaque pixels drawn from the hydrangea palettes (not leaves, not shadow)
        flowers = [(px[x, y][0], px[x, y][1], px[x, y][2]) for y in range(CH) for x in range(CW)
                   if px[x, y][3] == 255 and px[x, y] in FLOWER_SET]
        mean = tuple(sum(v[i] for v in flowers) / len(flowers) for i in range(3)) if flowers else (0, 0, 0)
        stats.append((mean, len(flowers)))
        check(35 <= w <= 37, f'bush {c}: width {w} outside 35..37')
        check(22 <= h <= 24, f'bush {c}: height {h} outside 22..24')
        check(abs(cx - PIVOT[0]) <= 0.25, f'bush {c}: not centred on the pivot (cx={cx})')
        check(opq[3] == 74, f'bush {c}: base row {opq[3]} != 74 (foliage should end on row 73)')
        check(shadow >= 80, f'bush {c}: contact shadow missing ({shadow})')
        check(len(flowers) >= 350, f'bush {c}: only {len(flowers)} flower pixels')
        print(f'  bush {c}: opaque={opq} {w}x{h} cx={cx:.1f} visible={vis} shadow_px={shadow} '
              f'flower_px={len(flowers)} mean_flower_rgb=({mean[0]:.0f},{mean[1]:.0f},{mean[2]:.0f})')
    # palette variety: blue is bluer than purple; lavender is lighter than purple; twilight mixes in lilac
    (mp, _), (ml, _), (mb, _), (mt, _) = stats
    check(mb[2] - mb[0] > mp[2] - mp[0] + 20, 'blue bush is not distinctly bluer than purple')
    check(sum(ml) > sum(mp) + 20, 'lavender bush is not lighter than purple')
    check(mt[0] > mp[0] + 12, 'twilight bush has no lilac warmth')
    for i in range(COLS):
        for j in range(i + 1, COLS):
            check(_diff(bushes[i], bushes[j]) > 200, f'bushes {i} and {j} are too similar')

    # ---- row 2: grasses
    print('row 2 - grasses')
    grasses = [cells[(c, 2)] for c in range(COLS)]
    for c, cell in enumerate(grasses):
        opq = _bbox(cell, 'opaque')
        vis = _bbox(cell, 'visible')
        w, h = opq[2] - opq[0], opq[3] - opq[1]
        px = cell.load()
        opaque = _count(cell, lambda p: p[3] == 255)
        bright = _count(cell, lambda p: p[3] == 255 and p[0] > 215 and p[1] > 160)
        coverage = opaque / float(w * h)
        check(18 <= w <= 32, f'grass {c}: width {w} outside 18..32')
        check(10 <= h <= 24, f'grass {c}: height {h} outside 10..24')
        check(70 <= opq[3] <= 74, f'grass {c}: root row {opq[3]} not at the pivot ground line')
        check(coverage < 0.42, f'grass {c}: too dense for an airy scatter ({coverage:.2f})')
        check(bright >= 8, f'grass {c}: only {bright} flower pixels')
        print(f'  grass {c}: opaque={opq} {w}x{h} visible={vis} opaque_px={opaque} coverage={coverage:.2f} flowers_px={bright}')
    for i in range(COLS):
        for j in range(i + 1, COLS):
            check(_diff(grasses[i], grasses[j]) > 120, f'grasses {i} and {j} are too similar')

    # ---- row 3: fence
    print('row 3 - fence')
    fences = [cells[(c, 3)] for c in range(COLS)]
    for c, cell in enumerate(fences):
        opq = _bbox(cell, 'opaque')
        vis = _bbox(cell, 'visible')
        check(opq[0] == FENCE_X and opq[2] == FENCE_X + 16, f'fence {c}: opaque x-range {opq[0]}..{opq[2]} is not 24..40')
        check(vis[0] >= FENCE_X and vis[2] <= FENCE_X + 16, f'fence {c}: content leaks outside the 16 px column ({vis})')
        expected_bottom = 76 if c in (0, 1, 2) else 74
        check(opq[3] == expected_bottom, f'fence {c}: base row {opq[3]} != {expected_bottom}')
        expected_top = 52 if c in (0, 1, 2) else 55
        check(opq[1] == expected_top, f'fence {c}: top row {opq[1]} != {expected_top}')
        print(f'  fence {c} ({FENCE_COLS[c][0]}): opaque={opq} visible={vis}')
    # through-sides must be pixel-identical wherever they appear
    check(_cols_equal(fences[1], fences[3], 24, 31), 'joins-left side of col 1 and col 3 differ')
    check(_cols_equal(fences[2], fences[3], 32, 39), 'joins-right side of col 2 and col 3 differ')
    # finished ends share the same posts
    check(_cols_equal(fences[0], fences[2], 24, 28), 'left posts of col 0 and col 2 differ')
    check(_cols_equal(fences[0], fences[1], 35, 39), 'right posts of col 0 and col 1 differ')

    def body_runs(cell):
        """Opaque runs along row 71 (below both rails) in fence offsets 0..15."""
        px = cell.load()
        out, start = [], None
        for ox in range(16):
            solid = px[FENCE_X + ox, 71][3] == 255
            if solid and start is None:
                start = ox
            elif not solid and start is not None:
                out.append((start, ox - 1))
                start = None
        if start is not None:
            out.append((start, 15))
        return out

    expected_runs = {0: [(0, 4), (6, 9), (11, 15)], 1: [(1, 4), (11, 15)], 2: [(0, 4), (9, 12)], 3: [(1, 4), (9, 12)]}
    for c in range(COLS):
        got = body_runs(fences[c])
        check(got == expected_runs[c], f'fence {c}: body runs {got} != {expected_runs[c]}')
    # canonical run: col2 + col3 + col3 + col1. Picket pitch across the whole run must be 8 px.
    run_w = 4 * 16
    run = Image.new('RGBA', (run_w, CH), (0, 0, 0, 0))
    for i, c in enumerate((2, 3, 3, 1)):
        run.paste(fences[c].crop((FENCE_X, 0, FENCE_X + 16, CH)), (i * 16, 0))
    rp = run.load()
    body_row = 71  # below both rails: only pickets and posts are opaque here
    runs, start = [], None
    for x in range(run_w):
        solid = rp[x, body_row][3] == 255
        if solid and start is None:
            start = x
        elif not solid and start is not None:
            runs.append((start, x - 1))
            start = None
    if start is not None:
        runs.append((start, run_w - 1))
    pickets = runs[1:-1]
    starts = [r[0] for r in pickets]
    check(len(pickets) >= 4 and all(b - a == 8 for a, b in zip(starts, starts[1:])), f'fence run picket pitch not 8 px: {runs}')
    check(all(r[1] - r[0] == 3 for r in pickets), f'fence run pickets are not 4 px wide: {runs}')
    check(runs[0][0] == 0 and runs[0][1] == 4 and runs[-1][1] == run_w - 1 and runs[-1][1] - runs[-1][0] == 4,
          f'fence run end posts wrong: {runs}')
    # rails must be continuous across the run at the rail rows
    for row in RAIL_ROWS:
        check(all(rp[x, row][3] == 255 for x in range(run_w)), f'fence run rail row {row} has a gap')
    print(f'  canonical run col2+col3+col3+col1 body runs (row {body_row}): {runs}')

    for mask in range(4, 16):
        tile = cells[mask % 4, 3 + mask // 4]
        alpha = tile.getchannel('A')
        for side, x in ((1, 24), (2, 39)):
            for y in RAIL_ROWS:
                check((alpha.getpixel((x, y)) == 255) == bool(mask & side), f'fence {mask}: wrong arm at {x},{y}')
        check((alpha.getpixel((31, 48)) == 255) == bool(mask & 4), f'fence {mask}: wrong north edge')
        if mask & 8:
            check(all(alpha.getpixel((31, y)) == 255 for y in range(52, 64)), f'fence {mask}: gap before next tile')

    if failures:
        print('\nVERIFY FAILED:')
        for f in failures:
            print('  -', f)
        raise SystemExit(1)
    print(f'\nall {COLS * ROWS} cells verified: {sheet.width}x{sheet.height} RGBA, pivot (32,72)')


if __name__ == '__main__':
    generate()
    verify()
