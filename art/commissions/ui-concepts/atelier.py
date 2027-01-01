from PIL import (
    Image as I,
    ImageDraw as D,
    ImageFont,
    ImageFilter,
    ImageOps,
    ImageEnhance,
)
from pathlib import Path
from functools import lru_cache
import random, math

out = Path(__file__).resolve().parent
root = out.parents[2]
coast = root / "src/Game/assets/original/seaside"
bloom = out.parent / "08-bloom-lane-32"
N = I.Resampling.NEAREST


def load(p):
    return I.open(p).convert("RGBA")


def asset(n):
    return load(coast / (n + ".png"))


ink = "#202439"
cream = "#fff3d4"
gold = "#f2c179"
mint = "#9ee2ce"
pink = "#ff9c83"
blue = "#809ddf"


def canvas(w=1920, h=1080):
    return I.new("RGBA", (w, h))


def stamp(im, p, x, y, k=1):
    im.alpha_composite(p.convert("RGBA").resize((p.width * k, p.height * k), N), (x, y))


def pen(im):
    d = D.Draw(im)
    return (
        d,
        lambda *a: d.polygon(list(zip(a[1::2], a[2::2])), a[0]),
        lambda c, *a: d.ellipse(a, c),
        lambda c, *a: d.rectangle(a, c),
    )


def portrait(who="aki", smile=False):
    im = canvas(88, 88)
    d, p, e, r = pen(im)
    hair, shade, shine, cloth, light = {
        "aki": ("#333046", "#514457", "#796273", "#216573", "#55aaa3"),
        "you": ("#452737", "#743e45", "#a05b53", "#a23c42", "#e46e53"),
        "mio": ("#352437", "#563646", "#845055", "#a44060", "#ed8284"),
    }[who]
    skin = "#ffd2a0"
    s = "#da8167"
    hl = "#ffe4b4"
    k = "#241c30"
    if who != "aki":
        for x in (6, 61):
            e(k, x, 34, x + 22, 73)
            e(hair, x + 2, 37, x + 19, 70)
    p(k, 3, 87, 8, 74, 15, 69, 32, 63, 34, 53, 54, 53, 57, 63, 76, 70, 82, 77, 85, 87)
    p(cloth, 5, 87, 10, 75, 29, 66, 44, 78, 58, 65, 76, 73, 83, 87)
    p(light, 8, 85, 12, 75, 27, 68, 35, 81, 18, 76, 15, 85)
    p(light, 61, 68, 76, 74, 79, 82, 70, 78, 64, 85, 50, 85)
    p(cream, 29, 64, 44, 72, 58, 63, 66, 68, 54, 81, 45, 76, 39, 82, 24, 68)
    p(s, 34, 56, 54, 55, 54, 66, 44, 74, 34, 66)
    p(skin, 36, 62, 48, 67, 43, 71, 36, 67)
    e(k, 13, 4, 74, 62)
    e(hair, 14, 6, 73, 60)
    for x in (15, 61):
        e(k, x, 38, x + 11, 52)
        e(s, x + 2, 40, x + 10, 50)
        e(skin, x + 3, 40, x + 8, 45)
    for c, b in [(k, 0), (s, 2), (skin, 4)]:
        p(
            c,
            19 + b,
            29,
            64 - b,
            23,
            65 - b,
            45,
            60 - b,
            56,
            48,
            65 - b,
            40,
            66 - b,
            29 + b,
            59,
            22 + b,
            52,
        )
    p(hl, 25, 34, 55, 27, 60, 38, 57, 52, 44, 61, 34, 59, 26, 52)
    for x in (28, 48):
        p("#783f3e", x - 2, 36, x + 3, 33, x + 9, 34, x + 9, 35, x + 3, 35)
        e("#f69d80", x - 3, 48, x + 6, 50)
        r("#ffbe90", x, 48, x + 1, 49)
        if smile:
            d.line((x, 44, x + 3, 41, x + 7, 43), k, 2)
        else:
            e("#fff7d3", x, 39, x + 9, 46)
            e(k, x + 2, 39, x + 7, 46)
            r("#945045", x + 3, 44, x + 6, 45)
            r("white", x + 3, 40, x + 4, 41)
            d.line((x, 40, x + 3, 39, x + 8, 39), k, 2)
    p(s, 41, 46, 40, 49, 43, 49)
    d.line((38, 54, 42, 55 if smile else 54, 46, 53 if smile else 54), "#923f44", 1)
    r(cream, 40, 56, 43, 56)
    p(
        k,
        13,
        41,
        10,
        30,
        13,
        21,
        10,
        22,
        19,
        12,
        29,
        7,
        27,
        3,
        41,
        5,
        51,
        2,
        49,
        5,
        63,
        10,
        74,
        20,
        78,
        30,
        73,
        28,
        72,
        41,
        67,
        38,
        64,
        47,
        60,
        34,
        52,
        24,
        56,
        34,
        47,
        31,
        41,
        26,
        33,
        33,
        35,
        28,
        25,
        37,
        23,
        46,
        19,
        36,
    )
    p(
        hair,
        14,
        36,
        14,
        25,
        20,
        16,
        16,
        18,
        29,
        9,
        34,
        8,
        33,
        6,
        42,
        7,
        48,
        5,
        47,
        7,
        60,
        11,
        71,
        21,
        74,
        27,
        70,
        25,
        70,
        36,
        65,
        32,
        64,
        39,
        60,
        30,
        49,
        19,
        53,
        31,
        42,
        24,
        38,
        28,
        40,
        21,
        26,
        33,
        23,
        38,
        20,
        29,
    )
    p(
        shade,
        15,
        27,
        24,
        15,
        37,
        9,
        53,
        10,
        63,
        14,
        70,
        23,
        57,
        17,
        61,
        22,
        48,
        16,
        49,
        23,
        43,
        17,
        34,
        24,
        38,
        17,
        23,
        29,
        27,
        21,
    )
    for x, y, w in [
        (18, 21, 6),
        (24, 17, 7),
        (32, 15, 4),
        (39, 14, 4),
        (54, 14, 7),
        (60, 17, 4),
        (65, 21, 3),
    ]:
        p(shine, x, y + 2, x + w, y - 2, x + w - 2, y + 1, x, y + 3)
    if who == "you":
        e(pink, 56, 16, 66, 24)
        e(gold, 53, 19, 59, 25)
    if who == "mio":
        r(gold, 19, 25, 27, 27)
    r(gold, 44, 81, 46, 83)
    return im


def icon(n):
    im = canvas(32, 32)
    d, p, e, r = pen(im)
    k = "#191e35"
    w = "#fff5d6"
    a = "#5bbada"
    b = "#306297"
    if n in ["cup", "mug"]:
        if n == "mug":
            a, b = "#fa8968", "#ad4150"
            e(k, 17, 9, 31, 24)
            e(a, 19, 11, 29, 22)
            d.ellipse((21, 13, 27, 20), (0, 0, 0, 0))
        for c, t in [(k, 0), (b, 2), (a, 4)]:
            p(c, 3 + t, 8, 25 - t, 8, 23 - t, 25, 19, 28 - t, 9, 28 - t, 5 + t, 25)
        r(w, 9, 13, 10, 21)
        r(w, 12, 22, 17, 22)
        r(w, 18, 18, 19, 20)
        e(k, 3, 4, 25, 12)
        e(w, 4, 5, 24, 11)
        e(b, 6, 6, 22, 10)
        e(a, 9, 8, 21, 10)
        r(w, 10, 8, 14, 8)
    elif n == "drop":
        for c, t in [(k, 0), (b, 2), (a, 4)]:
            e(c, 5 + t, 10 + t, 26 - t, 30 - t)
            p(c, 5 + t, 19, 16, 1 + t, 26 - t, 19)
        e(mint, 9, 17, 17, 24)
        r(w, 11, 16, 13, 20)
        r(w, 14, 22, 16, 23)
    elif n in ["sun", "dusk", "rain", "mist"]:
        if n in ["sun", "dusk"]:
            for i in range(8):
                x, y = math.cos(i * 0.7854), math.sin(i * 0.7854)
                d.line((16 + x * 11, 16 + y * 11, 16 + x * 15, 16 + y * 15), gold, 2)
            e(k, 6, 6, 26, 26)
            e("#e78752", 7, 7, 25, 25)
            e(gold, 8, 7, 24, 22)
            e(w, 11, 9, 17, 12)
            if n == "sun":
                return im
        for x, y, z in [(3, 11, 10), (9, 6, 14), (19, 11, 10)]:
            e("#4e6289", x - 1, y - 1, x + z + 1, y + z + 1)
            e("#b3cbe2", x, y, x + z, y + z)
            e(w, x + 1, y, x + z - 1, y + z - 4)
        r("#b3cbe2", 7, 17, 25, 20)
        if n == "rain":
            for x in (7, 15, 23):
                d.line((x + 2, 23, x, 28), a, 3)
        else:
            r(mint, 2, 23, 20, 24)
            r(w, 12, 27, 29, 28)
    elif n == "meal":
        e(k, 3, 8, 28, 24)
        e(w, 5, 9, 26, 22)
        r(k, 10, 25, 21, 29)
        e("#ad4350", 3, 9, 28, 27)
        e(k, 2, 12, 29, 20)
        e(w, 4, 7, 27, 18)
        r(pink, 6, 20, 25, 21)
        e("#df5545", 12, 10, 18, 15)
        d.line((18, 9, 29, 2), gold, 2)
        d.line((19, 11, 30, 6), gold, 2)
    elif n == "moon":
        e(k, 3, 3, 28, 29)
        e(gold, 4, 4, 27, 27)
        e(w, 6, 5, 24, 24)
        d.ellipse((12, 0, 31, 20), (0, 0, 0, 0))
        p(gold, 22, 4, 24, 10, 29, 12, 24, 13, 22, 18, 20, 13, 15, 12, 20, 10)
    elif n == "book":
        for x, c in [(2, mint), (16, blue)]:
            r(k, x - 1, 7, x + 14, 27)
            r(c, x, 8, x + 13, 26)
            p(w, x + 1, 5, x + 10, 6, x + 12, 9, x + 12, 24, x + 7, 22, x + 1, 22)
            [r("#c3906e", x + 3, y, x + 9, y) for y in (11, 14, 17)]
        r(pink, 20, 6, 22, 15)
    elif n == "talk":
        for x, y, c in [(9, 11, pink), (1, 4, mint)]:
            e(k, x, y, x + 21, y + 15)
            e(c, x + 1, y + 1, x + 20, y + 14)
            p(c, x + 5, y + 13, x + 4, y + 18, x + 11, y + 13)
        for x in (6, 11, 16):
            r(k, x, 11, x + 1, 12)
    elif n == "hand":
        for c, t in [(k, 0), ("#ec9968", 1), ("#ffdaa4", 2)]:
            e(c, 6 + t, 11 + t, 26 - t, 29 - t)
            r(c, 10 + t, 21, 23 - t, 31 - t)
            for x, y in [(6, 8), (11, 4), (16, 2), (21, 6)]:
                d.rounded_rectangle((x + t, y + t, x + 5 - t, 20), 2, c)
            d.line((23, 22, 30, 13), c, 6 - t * 2)
        r(w, 11, 27, 22, 29)
    elif n == "rice":
        for c, t in [(k, 0), ("#dbc7ac", 2), (w, 4)]:
            p(
                c,
                2 + t,
                22,
                12,
                5 + t,
                19,
                5 + t,
                29 - t,
                22,
                27 - t,
                27 - t,
                4 + t,
                27 - t,
            )
        r(k, 11, 18, 20, 27)
        r("#396061", 12, 19, 17, 24)
        r("#b38665", 15, 11, 16, 12)
    return im


icons = {
    n: icon(n)
    for n in "meal drop moon book talk cup mug hand sun dusk rain mist rice".split()
}
icons["right"] = ImageOps.mirror(icons["hand"])


def spray():
    im = canvas(62, 46)
    d, p, e, r = pen(im)
    rng = random.Random(8)
    for x, y, a, b in [
        (32, 40, 1, 17),
        (29, 37, 59, 6),
        (15, 34, 58, 32),
        (28, 30, 8, 3),
    ]:
        p("#193849", x, y, a, y - 3, a, b, x, b + 6)
        p("#407e76", x, y, a, y - 6, a, b)
        d.line((x, y, a, b), "#9ac597")
    for X, Y, pal in [
        (39, 20, ["#433c80", "#7366b1", "#b8a1f8"]),
        (17, 27, ["#294d89", "#558dd3", "#91d5fc"]),
        (27, 14, ["#53418d", "#9381d6", "#d8bafa"]),
    ]:
        e(pal[0], X - 13, Y - 10, X + 13, Y + 12)
        for i in range(24):
            x = X + int(11 * math.sin(i * 2.4) * (i / 24) ** 0.5)
            y = Y + int(9 * math.cos(i * 2.4) * (i / 24) ** 0.5)
            for j, h in [(-2, -1), (1, -2), (2, 1), (-1, 2)]:
                e(pal[1], x + j - 1, y + h - 1, x + j + 2, y + h + 2)
                r(
                    pal[2 if rng.random() > 0.25 else 1],
                    x + j,
                    y + h - 1,
                    x + j + 1,
                    y + h,
                )
            r(cream, x, y, x + 1, y)
    return im


flowers = spray()


@lru_cache(None)
def world(n):
    if n.startswith("in"):
        im = load(root / "docs/images/public-place.png").resize((1920, 1080), N)
        stamp(im, asset("inside"), 240, -36, 9)

        def thing(name, x, y):
            stamp(im, asset(name), 240 + 9 * x, -36 + 9 * y, 9)

        for v in [
            ("wardrobe", 10, 10),
            ("sink", 54, 18),
            ("cupboard", 70, 2),
            ("pot", 93, 15),
            ("bed", 116, 18),
            ("table", 45, 42),
            ("chair", 29, 50),
            ("pot", 9, 94),
            ("futon", 115, 84),
        ]:
            thing(*v)
        if n == "insink":
            thing("traveller", 55, 27)
        elif n == "instore":
            thing("traveller", 73, 27)
        elif n != "inbuild":
            thing("traveller", 54, 68)
        if n == "intable":
            thing("cup_blue", 47, 43)
            thing("cup_coral", 62, 43)
        if n not in ("inbuild", "insink", "instore"):
            thing("onigiri", 54, 53)
    elif n in ("talk", "hear", "garden"):
        im = (
            load(out.parent / "09-stillwater-32/stillwater.png")
            .crop((0, 65, 640, 425))
            .resize((1920, 1080), N)
        )
        for name, x, y in (
            [("aki", 530, 490), ("mio" if n == "hear" else "traveller", 405, 537)]
            if n != "garden"
            else [("traveller", 465, 525)]
        ):
            stamp(im, asset(name), x, y, 6)
    elif n == "market":
        im = (
            load(out.parent / "05-market-32/review/market-preview.png")
            .crop((0, 244, 640, 604))
            .resize((1920, 1080), N)
        )
        stamp(im, asset("traveller"), 784, 797, 6)
    elif n == "bar":
        im = (
            load(out.parent / "06-izakaya-32/review/izakaya-preview.png")
            .crop((0, 0, 768, 432))
            .resize((1920, 1080), N)
        )
    elif n == "tide":
        im = load(root / "docs/images/public-place.png").resize((1920, 1080), N)
    else:
        im = (
            load(bloom / "bloom-lane.png")
            .crop((395, 102, 1035, 462))
            .resize((1920, 1080), N)
        )
        stamp(im, asset("traveller" if n != "observe" else "aki"), 912, 704, 6)
        if n in ("rain", "evening", "observe", "title"):
            dark = I.blend(
                im, I.new("RGBA", im.size, "#262053"), 0.47 if n != "rain" else 0.32
            )
            im = I.composite(
                im, dark, im.convert("L").point(lambda a: max(0, (a - 180) * 3))
            )
        if n == "rain":
            rain = canvas()
            d = D.Draw(rain)
            rng = random.Random(16)
            for i in range(1550):
                x = rng.randrange(1920)
                y = rng.randrange(1080)
                l = rng.randrange(6, 31)
                d.line(
                    (x, y, x - l // 4, y + l),
                    (199, 222, 255, rng.randrange(35, 145)),
                    rng.randint(1, 2),
                )
            im.alpha_composite(rain)
    mask = (
        I.radial_gradient("L")
        .resize(im.size)
        .point(lambda t: int(110 * (t / 255) ** 3))
    )
    im.alpha_composite(
        I.merge("RGBA", (*I.new("RGB", im.size, "#10142d").split(), mask))
    )
    return im.convert("RGB")
