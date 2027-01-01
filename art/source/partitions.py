"""Original 16 x 32 shoji partition wall tile for playable room layouts.

The bottom 16 pixels sit on the room footprint cell; the top 16 pixels rise
above it, matching the 2x pixel scale of the other seaside room pieces.
Run directly to rebuild the PNG: python -B art/source/partitions.py
"""
from pathlib import Path

from joinery import tone
from locale_pixels import PLASTER, WOOD, Pixels

WIDTH, HEIGHT = 16, 32
FOOTPRINT_TOP = 16


def build_partition(out):
    p = Pixels((WIDTH, HEIGHT), (0, 0), 47)

    # Base timber so contiguous wall pieces never show transparent seams.
    p.box(0, 0, WIDTH, HEIGHT, tone(WOOD, 12))

    # Shoji paper panes and kumiko lattice. The lattice sits above the rail
    # line so the lower half reads as a grounded timber partition base.
    for v in range(2, 18):
        for u in range(2, 14):
            if u in (5, 10) or v in (7, 12):
                # Thin wooden lattice bars, lit from the upper left.
                light = 27
                if u == 5 or v == 7:
                    light += 4
                if u == 10 or v == 12:
                    light -= 3
                p.box(u, v, 1, 1, tone(WOOD, light))
                continue
            pane_x = 0 if u < 5 else (1 if u < 10 else 2)
            pane_y = 0 if v < 7 else (1 if v < 12 else 2)
            # Washi paper: warm cream panes shaded by the surrounding frame.
            light = 37 - pane_y * 2 - (1 if pane_x == 2 else 0)
            if u in (2, 11) or (v == 2 and pane_y == 0):
                light += 1
            if u in (4, 9, 13) or v in (6, 11, 17):
                light -= 2
            if (u * 7 + v * 3) % 11 == 0:
                light -= 1
            if (u + v * 5) % 13 == 0:
                light += 1
            p.box(u, v, 1, 1, tone(PLASTER, max(28, min(39, light))))

    # Lower rail between paper and kickboard.
    for u in range(2, 14):
        p.box(u, 18, 1, 1, tone(WOOD, 35))
        p.box(u, 19, 1, 1, tone(WOOD, 23))
        p.box(u, 20, 1, 1, tone(WOOD, 8))
    # A small brass pull gives the warm timber a recognisable joinery accent.
    p.box(11, 18, 1, 2, tone(WOOD, 40))
    p.box(11, 19, 1, 1, tone(WOOD, 13))

    # Cedar kickboard with vertical boards, grooves and bevel highlights.
    for v in range(21, 28):
        for u in range(2, 14):
            board = 0 if u < 5 else (1 if u < 10 else 2)
            light = 28 - board + (2 if v == 21 else 0) - (3 if v == 27 else 0)
            if u in (5, 10):
                light = 9
            elif u in (6, 11):
                light += 5
            elif (u * 5 + v * 3 + board * 7) % 9 == 0:
                light -= 2
            p.box(u, v, 1, 1, tone(WOOD, max(4, min(36, light))))

    # Side posts frame each bay; adjacent tiles repeat the post as a seam.
    for v in range(2, 28):
        p.box(0, v, 1, 1, tone(WOOD, 7))
        p.box(1, v, 1, 1, tone(WOOD, 30 + (1 if v % 8 == 0 else 0)))
        p.box(14, v, 1, 1, tone(WOOD, 19))
        p.box(15, v, 1, 1, tone(WOOD, 6))

    # Top cap rail.
    for u in range(WIDTH):
        p.box(u, 0, 1, 1, tone(WOOD, 17 if u in (0, 15) else 38))
        p.box(u, 1, 1, 1, tone(WOOD, 10 if u in (0, 15) else 23))

    # Bottom sill: the last rows ground the piece on its footprint cell.
    for u in range(WIDTH):
        p.box(u, 28, 1, 1, tone(WOOD, 36))
        p.box(u, 29, 1, 1, tone(WOOD, 25))
        p.box(u, 30, 1, 1, tone(WOOD, 12))
        p.box(u, 31, 1, 1, tone(WOOD, 5))

    # The paper panes are opaque; keep a defensive assertion on the source art.
    assert p.image.size == (WIDTH, HEIGHT)
    assert p.image.getchannel("A").getextrema() == (255, 255)
    out.mkdir(parents=True, exist_ok=True)
    p.image.save(out / "partition.png")


if __name__ == "__main__":
    output = Path(__file__).resolve().parents[2] / "src/Game/assets/original/seaside"
    build_partition(output)
    print(f"Wrote {output / 'partition.png'} ({WIDTH} x {HEIGHT})")
