"""Original Project Engawa kitchen-item pixel art.

Deterministic 12x12 sprites drawn from ASCII pixel grids (Pillow only).
Rebuild + verify: python art/source/kitchen.py

Writes four transparent PNGs into src/Game/assets/original/seaside/:
  cup_blue.png, cup_coral.png, onigiri.png, hat.png
"""
from pathlib import Path
from PIL import Image

SIZE = 12
OUT = Path(__file__).resolve().parents[2] / 'src/Game/assets/original/seaside'

# Shared tones -------------------------------------------------------------
# Dark warm navy-brown outline, used on every sprite.
INK = (0x2b, 0x21, 0x36, 255)
# Subtle contact shadow: same warm navy hue, translucent.
SHADOW_SOFT = (0x21, 0x18, 0x2d, 72)
SHADOW_CORE = (0x21, 0x18, 0x2d, 128)

SPRITES = {
    # Rich sky-blue ceramic teacup: white inside rim, glossy bowl, small foot.
    'cup_blue': (
        [
            '............',
            '...kkkkkk...',
            '.kkwggggwkk.',
            '.kwwwwwwwgk.',
            '.klhbbbbsdk.',
            '.klhbbbbsdk.',
            '.klhbbbbsdk.',
            '.kllbbbbsdk.',
            '..kllbbsdk..',
            '...klbsdk...',
            '...,kkkk,...',
            '..,;;;;;;,..',
        ],
        {
            'k': INK, ',': SHADOW_SOFT, ';': SHADOW_CORE,
            'w': (0xff, 0xf6, 0xe6, 255),  # warm ceramic white
            'g': (0xd9, 0xcd, 0xbd, 255),  # inside / lip shade
            'h': (0xc4, 0xee, 0xff, 255),  # glaze specular
            'l': (0x6e, 0xc5, 0xf0, 255),  # light sky blue
            'b': (0x3b, 0x98, 0xdc, 255),  # rich sky blue
            's': (0x2a, 0x6e, 0xb2, 255),  # blue shadow
            'd': (0x1c, 0x4a, 0x80, 255),  # deep blue shadow
        },
    ),
    # Coral-red handled coffee mug with white rim and dark coffee inside.
    'cup_coral': (
        [
            '............',
            '..kkkkkk....',
            '.kwoqoowk...',
            '.kwwwwwwkkk.',
            '.kRprrrdkRk.',
            '.kRprrrdk.k.',
            '.kRprrrdk.k.',
            '.kRrrrddkrk.',
            '.kRrrrddkkk.',
            '.kdddddDk...',
            '.,kkkkkk,,..',
            '.,;;;;;;;,..',
        ],
        {
            'k': INK, ',': SHADOW_SOFT, ';': SHADOW_CORE,
            'w': (0xff, 0xf6, 0xe6, 255),  # rim white
            'o': (0x3a, 0x22, 0x28, 255),  # dark coffee
            'q': (0x77, 0x46, 0x3c, 255),  # coffee reflection
            'p': (0xff, 0x9e, 0x88, 255),  # coral specular
            'R': (0xf4, 0x70, 0x5f, 255),  # light coral
            'r': (0xdd, 0x4f, 0x48, 255),  # coral red
            'd': (0xad, 0x33, 0x40, 255),  # coral shadow
            'D': (0x7e, 0x24, 0x38, 255),  # deep coral shadow
        },
    ),
    # White rice triangle with a dark nori band wrapped around the base.
    'onigiri': (
        [
            '............',
            '.....kk.....',
            '....kWwk....',
            '...kWwwgk...',
            '...kWwwgk...',
            '..kWwwwggk..',
            '..kWwwwggk..',
            '.kWwwwwwggk.',
            '.kWwlmmnggk.',
            '.kwwmmnnggk.',
            '..kknnnnkk..',
            '.,;;;;;;;;,.',
        ],
        {
            'k': INK, ',': SHADOW_SOFT, ';': SHADOW_CORE,
            'W': (0xff, 0xff, 0xff, 255),  # lit rice highlight
            'w': (0xff, 0xf7, 0xe6, 255),  # rice white
            'g': (0xdd, 0xd0, 0xbe, 255),  # rice shadow
            'l': (0x55, 0x86, 0x62, 255),  # nori sheen
            'm': (0x33, 0x5a, 0x49, 255),  # nori mid
            'n': (0x1f, 0x3a, 0x33, 255),  # nori deep
        },
    ),
    # Straw sun hat: golden dome, red ribbon, wide shaded brim.
    'hat': (
        [
            '............',
            '....kkkk....',
            '...kYYyyk...',
            '..kYYyyyok..',
            '..kYyyyyok..',
            '..kRprrddk..',
            '..kRrrrddk..',
            'kYYYyyyyyyok',
            'kYYyyyyyyook',
            'kyyyyyyooOOk',
            '.kkkkkkkkkk.',
            '.,;;;;;;;;,.',
        ],
        {
            'k': INK, ',': SHADOW_SOFT, ';': SHADOW_CORE,
            'Y': (0xff, 0xe8, 0x9c, 255),  # straw highlight
            'y': (0xf2, 0xc8, 0x66, 255),  # golden straw
            'o': (0xcc, 0x9a, 0x46, 255),  # straw shadow
            'O': (0x98, 0x67, 0x30, 255),  # deep straw shadow
            'p': (0xff, 0x8e, 0x7c, 255),  # ribbon specular
            'R': (0xf2, 0x5c, 0x50, 255),  # light ribbon red
            'r': (0xd6, 0x3e, 0x3c, 255),  # ribbon red
            'd': (0x9e, 0x29, 0x37, 255),  # ribbon shadow
        },
    ),
}


def render(rows, colors):
    """Turn a 12x12 character grid into an RGBA image."""
    assert len(rows) == SIZE, f'expected {SIZE} rows, got {len(rows)}'
    img = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
    px = img.load()
    for y, row in enumerate(rows):
        assert len(row) == SIZE, f'row {y} has {len(row)} columns: {row!r}'
        for x, ch in enumerate(row):
            if ch == '.':
                continue
            px[x, y] = colors[ch]
    return img


def generate():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, (rows, colors) in SPRITES.items():
        img = render(rows, colors)
        img.save(OUT / f'{name}.png', optimize=False)
        print(f'wrote {OUT / (name + ".png")}')


def verify():
    """Check only the four generated files: size, mode, bbox, alignment, alpha."""
    ok = True
    for name in SPRITES:
        path = OUT / f'{name}.png'
        with Image.open(path) as im:
            im.load()
            assert im.mode == 'RGBA', f'{name}: expected RGBA, got {im.mode}'
            rgba = im.copy()
        w, h = rgba.size
        alpha = rgba.getchannel('A')
        solid = alpha.point(lambda a: 255 if a == 255 else 0)
        shadow = alpha.point(lambda a: 255 if 0 < a < 255 else 0)
        opaque_bbox = solid.getbbox()
        shadow_bbox = shadow.getbbox()
        visible_bbox = alpha.getbbox()
        hist = alpha.histogram()
        n_clear, n_semi, n_solid = hist[0], sum(hist[1:255]), hist[255]
        x0, y0, x1, y1 = opaque_bbox
        centre = (x0 + x1 - 1) / 2
        checks = {
            'size': (w, h) == (SIZE, SIZE),
            'top_row_1': y0 == 1,
            'bottom_row_10': y1 == 11,
            'centred_x': abs(centre - 5.5) <= 0.5,
            'shadow_on_bottom_rows': shadow_bbox is not None and shadow_bbox[1] >= 10 and shadow_bbox[3] == SIZE,
            'shadow_present': n_semi > 0,
            'pixels_accounted': n_clear + n_semi + n_solid == SIZE * SIZE,
        }
        passed = all(checks.values())
        ok = ok and passed
        print(
            f'{name:10s} {w}x{h} mode={rgba.mode} '
            f'opaque_bbox={opaque_bbox} shadow_bbox={shadow_bbox} '
            f'visible_bbox={visible_bbox} centre_x={centre:.1f} '
            f'alpha[clear={n_clear} shadow={n_semi} solid={n_solid}] '
            f'{"OK" if passed else "FAIL " + str([k for k, v in checks.items() if not v])}'
        )
    if not ok:
        raise SystemExit('verification failed')
    print('all four sprites verified')


if __name__ == '__main__':
    generate()
    verify()
