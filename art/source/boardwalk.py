from pathlib import Path
from random import Random

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "src/Game/assets/original/locales/boardwalk.png"
SIZE = 16
N, E, S, W = SIDES = (1, 2, 4, 8)
HORIZONTAL = E | W
VERTICAL = N | S

# Cross grain is shaded per board: bevel, face, lower face, and recess.
BOARD_ROWS = (
    ("#cda174", "#b78b62", "#ae8059", "#876145"),
    ("#c2986d", "#b18760", "#a57b58", "#835e44"),
    ("#d2a679", "#bd9167", "#b3855e", "#896348"),
    ("#c89d72", "#b98e65", "#aa7e59", "#825e44"),
)
WET = "#524c3f"
FASCIA = "#805e45"
MITRE = (133, 96, 70)
ROPE_SHADOW = "#72553f"
ROPE = "#dfbe8b"
POST_SIDE = "#624938"
POST_FACE = "#916b4a"
POST_CAP = "#d4ac77"


def tint(color, delta):
    return tuple(channel + delta for channel in bytes.fromhex(color[1:]))


def planking():
    """Build a weathered surface; the final recess is also the next tile's join."""
    im = Image.new("RGB", (SIZE, SIZE))
    d = ImageDraw.Draw(im)
    rng = Random(67)
    for board, colors in enumerate(BOARD_ROWS):
        x = board * 4
        for row, color in enumerate(colors):
            d.line((x + row, 0, x + row, 15), fill=color)
        for row, length, delta in ((0, 3, 6), (1, 4, 7), (1, 2, -10), (2, 3, -8), (2, 1, 12)):
            start = rng.randrange(2, 14 - length)
            d.line((x + row, start, x + row, start + length - 1), fill=tint(colors[row], delta))
        d.point((x + 1, 2 if board % 2 else 13), fill="#917057")
    return im


ACROSS_X = planking()
ACROSS_Y = ACROSS_X.transpose(Image.Transpose.TRANSPOSE)


def deck_surface(deck, water):
    openings = 15 ^ water
    # Keep boards square to a through-route, including the head of a T.
    for exits in (openings, deck):
        if exits & HORIZONTAL == HORIZONTAL:
            return ACROSS_X.copy()
        if exits & VERTICAL == VERTICAL:
            return ACROSS_Y.copy()
    if openings & HORIZONTAL and openings & VERTICAL:
        # Where the walk turns, cut the boards to a diagonal join.
        im = ACROSS_Y.copy()
        for y in range(SIZE):
            for x in range(SIZE):
                horizontal_reach = x if openings & E else 15 - x
                vertical_reach = y if openings & S else 15 - y
                if horizontal_reach > vertical_reach:
                    im.putpixel((x, y), ACROSS_X.getpixel((x, y)))
                elif horizontal_reach == vertical_reach:
                    im.putpixel((x, y), MITRE)
        return im
    # Terminal caps continue the alignment of their one approach.
    return (ACROSS_X if (openings or deck) & HORIZONTAL else ACROSS_Y).copy()


# Baselines of the railing and the two flanking edges in drawing order.
RAIL = {
    N: (1, W, E),
    E: (14, N, S),
    S: (12, W, E),
    W: (1, N, S),
}
EDGE = {N: 0, E: 15, S: 15, W: 0}


def rail_point(side, along, depth):
    return (along, depth) if side & VERTICAL else (depth, along)


def rope_seam(side):
    return RAIL[side][0] + (-1 if side == E else 1)


def rope_line(draw, points):
    draw.line([(x, y + 1) for x, y in points], fill=ROPE_SHADOW)
    draw.line(points, fill=ROPE)


def rail(draw, side, deck, water, posts):
    depth, first, last = RAIL[side]
    points = []
    anchors = []
    for flank, seam, setback in ((first, 0, 2), (last, 15, 13)):
        if water & flank:
            point = rail_point(side, RAIL[flank][0], depth)
            anchors.append(point)
        elif deck & flank:
            point = rail_point(side, seam, rope_seam(side))
        else:
            point = rail_point(side, setback, depth)
            anchors.append(point)
        points.append(point)

    if not anchors:
        center = rail_point(side, 8, depth)
        anchors.append(center)
    else:
        center = rail_point(side, 8, rope_seam(side))
    points.insert(1, center)

    rope_line(draw, points)
    posts.update(anchors)


def inside_corner(draw, horizontal, vertical, posts):
    # The two adjacent spans meet at a shared piling just inside the bend.
    x, y = rope_seam(horizontal), rope_seam(vertical)
    rope_line(draw, [(EDGE[horizontal], y), (x, y), (x, EDGE[vertical])])
    posts.add((x, y))


def tile(deck, water):
    im = deck_surface(deck, water)
    draw = ImageDraw.Draw(im)
    # Water-facing end grain and a lower, damp rim; open approaches stay flush.
    if water & N:
        draw.line((0, 0, 15, 0), fill=FASCIA)
    if water & E:
        draw.line((15, 0, 15, 15), fill=WET)
    if water & W:
        draw.line((0, 0, 0, 15), fill=FASCIA)
    if water & S:
        draw.line((0, 14, 15, 14), fill=FASCIA)
        draw.line((0, 15, 15, 15), fill=WET)
        draw.point([(x, 14) for x in (1, 5, 9, 13)], fill="#956d4e")

    posts = set()
    for side in SIDES:
        if water & side:
            rail(draw, side, deck, water, posts)
    # At a bend or T, tie off the ropes that reach the junction from its arms.
    if water and (deck | water) == 15:
        for horizontal in (E, W):
            for vertical in (N, S):
                if deck & horizontal and deck & vertical:
                    inside_corner(draw, horizontal, vertical, posts)
    for x, y in sorted(posts, key=lambda point: (point[1], point[0])):
        draw.rectangle((x - 1, y - 1, x + 1, y + 2), fill=POST_SIDE)
        draw.line((x - 1, y, x - 1, y + 1), fill=POST_FACE)
        draw.line((x - 1, y - 1, x, y - 1), fill=POST_CAP)
        draw.point((x, y), fill=ROPE)
    return im


def main():
    atlas = Image.new("RGBA", (SIZE * 16, SIZE * 16))
    for water in range(16):
        for deck in range(16):
            atlas.paste(tile(deck, water), (deck * SIZE, water * SIZE))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(OUT)
    print(f"wrote {OUT}")


if __name__ == "__main__":
    main()
