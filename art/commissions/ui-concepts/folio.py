"""A clothbound novel and a cast-metal desktop interface."""

import random, math
from PIL import ImageOps, ImageColor, ImageChops
import render as r
from render import I, D, canvas, out, stamp, t, pic, line, rect, circ, portrait

families = ["08-Marginalia", "09-Breakwater"]
r.families.extend(families)
paper = "#f6eacb"
pine = "#173f39"
brown = "#392a24"
rubric = "#953936"
foil = "#ebcc85"
ochre = "#a8834a"
serif = "pala"
it = "palai"
bold = "palab"


def grain(x, y, w, h, c, strength=7, cloth=False):
    rng = random.Random(31)
    size = (w, h)
    base = I.new("RGB", size, c)
    noise = I.frombytes("L", size, rng.randbytes(w * h)).point(
        lambda a: 128 + (a - 127) * strength / 128
    )
    if cloth:
        pen = D.Draw(noise)
        for i in range(0, w, 4):
            pen.line((i, 0, i, h), 119)
        for i in range(0, h, 4):
            pen.line((0, i, w, i), 137)
    r.ui.paste(ImageChops.add(base, I.merge("RGB", [noise] * 3), offset=-128), (x, y))


def ribbon(x, y, w, h, label):
    for a, c in [(3, "#32181366"), (0, rubric)]:
        r.d.polygon(
            [
                (x + a, y),
                (x + w + a, y),
                (x + w + a, y + h),
                (x + w // 2 + a, y + h - 14),
                (x + a, y + h),
            ],
            c,
        )
    for u in (x + 5, x + w - 5):
        line(u, y, u, y + h - 7, "#ce7770", 1)
    t(x + w // 2, y + h // 2 - 7, label, 24, paper, bold, "mm")


def sprig(x, y, scale=1, c=foil):
    # Engraved leafy printer's ornament
    for s in [-1, 1]:
        for i in range(1, 7):
            a = x + s * int(i * 10 * scale)
            b = y - int(math.sin(i / 2) * 8 * scale)
            line(x if i == 1 else last[0], y if i == 1 else last[1], a, b, c, 2)
            last = a, b
            v = (-1) ** i * scale
            r.d.polygon(
                [
                    (a, b),
                    (a + s * 2, b - 9 * v),
                    (a + s * 10, b - 14 * v),
                    (a + s * 8, b - 4 * v),
                ],
                c,
            )
    for u in range(6):
        circ(
            x + round(math.cos(u * 1.047) * 6), y + round(math.sin(u * 1.047) * 6), 4, c
        )
    circ(x, y, 3, rubric)


def cover(x, y, w, h):
    rect(x - 5, y + 6, w + 10, h + 6, "#1c120ca0", 7)
    rect(x - 3, y - 3, w + 6, h + 6, "#102822", 6)
    grain(x, y, w, h, pine, 9, True)
    for b in (7, 11):
        rect(x + b, y + b, w - 2 * b, h - 2 * b, None, 1, foil if b == 7 else ochre)


def spread(x, y, w, h):
    m = x + w // 2
    cover(x - 15, y - 9, w + 30, h + 34)
    for a in range(12, -1, -2):
        rect(x - a // 3, y + a, w + 2 * (a // 3), h, paper, 4, "#997447")
    grain(x, y, w, h, paper, 6)
    for s in (-1, 1):
        for j in range(56):
            f = math.exp(-j / 14)
            c = tuple(int(v - (82 if s == -1 else 56) * f) for v in (246, 234, 203))
            line(m + s * j, y, m + s * j, y + h - 1, c, 1)
        for j in range(9):
            line(m, y + h + j, m + s * 56, y + h - 1, "#ab885e", 1)
    ribbon(m + 40, y - 10, 43, 86, "")
    for i in [0, 1]:
        a = x + w // 4 + i * w // 2
        t(a, y + h - 22, str(24 + i), 17, brown, serif, "mm")
        line(a - 58, y + h - 23, a - 22, y + h - 23, ochre, 1)
        line(a + 22, y + h - 23, a + 58, y + h - 23, ochre, 1)


def etching(p, x, y, w, h):
    # Two inks and fine oblique hatch lines for the tipped-in illustrations.
    p = p.resize((w, h), I.Resampling.LANCZOS)
    gray = p.convert("L")
    pen = D.Draw(gray)
    for k in range(-h, w, 5):
        pen.line((k, h, k + h, 0), 151, 1)
    im = ImageOps.colorize(gray, "#241d1a", "#fff7d6", "#a67e56", midpoint=150)
    r.ui.paste(im, (x, y), p.getchannel("A"))


def book(j):
    cover(44, 40, 404, 102)
    ribbon(67, 39, 62, 129, "XII")
    t(155, 75, "DAY  TWELVE", 17, foil, bold)
    t(153, 111, "17:42", 33, paper, serif)
    t(299, 108, "Paused" if j == 2 else "Dusk  ·  2×", 23, foil, it)
    if j != 2:
        cover(1496, 42, 378, 86)
        sprig(1566, 88, 0.68)
        t(1635, 87, "Growing thirsty", 25, paper, it)
        for i, n in enumerate(["cup", "mug" if j else "right"]):
            x = 47 + 1410 * i
            cover(x, 918, 416, 108)
            grain(x + 15, 933, 386, 78, paper)
            ribbon(x + 28, 916, 48, 120, "QR"[i])
            etching(r.icons[n], x + 86, 939, 64, 64)
            t(
                x + 165,
                957,
                [
                    "Left   /   Blue cup",
                    "Right   /   Coral mug" if j else "Right   /   Empty",
                ][i],
                23,
                brown,
                bold,
            )
            t(
                x + 165,
                991,
                ["200 of 250 ml", "0 of 180 ml" if j else "Available"][i],
                21,
                rubric,
                it,
            )
        if not j:
            return
        spread(998, 269, 850, 491)
        t(1210, 323, "T H E   K I T C H E N", 17, rubric, bold, "mm")
        sprig(1210, 384, 0.9, ochre)
        etching(r.icons["rice"], 1149, 410, 122, 116)
        t(1210, 571, "On the table", 35, brown, bold, "mm")
        t(1210, 625, "One rice ball remains.", 25, brown, it, "mm")
        t(1210, 676, "1 of 4 places", 20, rubric, serif, "mm")
        x, y = 1640, 432
    else:
        spread(286, 661, 1348, 361)
        t(621, 705, "C H A P T E R    X I I", 18, rubric, bold, "mm")
        sprig(626, 759, 0.88, ochre)
        circ(424, 860, 97, None, ochre, 2)
        circ(424, 860, 90, None, ochre)
        p = portrait()
        mask = I.new("L", p.size)
        D.Draw(mask).ellipse((0, 0, 87, 87), 255)
        etching(I.composite(p, canvas(88, 88), mask), 338, 774, 172, 172)
        t(550, 816, "A", 76, rubric, serif)
        t(609, 828, "ki", 44, brown, serif)
        t(552, 883, "“I could really use a drink.”", 28, brown, it)
        t(555, 944, "Esc    Leave conversation", 19, rubric, serif)
        x, y = 1298, 776
    t(x, y - 76, "What will you do?" if j == 1 else "Your reply", 29, brown, it, "mm")
    line(x - 138, y - 47, x + 138, y - 47, ochre, 1)
    for i, l in enumerate(
        ["Set down blue cup", "Set down coral mug", "Take rice ball"]
        if j == 1
        else [
            "How are you?",
            "Hold hands   ·   Hands full",
            "Borrow your mug?",
            "See you!",
        ]
    ):
        v = y + i * (74 if j == 1 else 52)
        t(x, v, l, 25, rubric if i == 0 else brown, bold if i == 0 else serif, "mm")
        if not i:
            w = int(r.font(bold, 25).getlength(l) / 2)
            line(x - w, v + 19, x + w, v + 19, rubric, 2)
            t(x - w - 25, v, "›", 34, rubric, bold, "mm")
    if j == 1:
        t(x, 645, "Both hands are full.", 22, rubric, it, "mm")
    else:
        spread_layer = r.ui.crop((0, 640, 1920, 1060))
        r.ui.paste((0, 0, 0, 0), (0, 640, 1920, 1080))
        r.ui.alpha_composite(spread_layer, (0, 660))


black = "#110f10"
bronze = "#a9713e"
glint = "#f0cb87"
ash = "#514d4b"
iron = "#26252b"
bone = "#f7e3b5"
hot = "#ffae4d"
pale = "#cbb89e"
typeface = "georgiab"


def bevel(x, y, w, h, metal=False, cut=False):
    colors = (
        [black, "#d49b5d", "#96643d", "#462a20", "#231616"]
        if metal
        else [black, "#989182", "#645f59", "#39353a", "#171517"]
    )
    if cut:
        colors = colors[::-1]
    for i in range(5):
        a = x + i * 2
        b = y + i * 2
        u = x + w - 1 - i * 2
        v = y + h - 1 - i * 2
        line(a, b, u, b, colors[i], 2)
        line(a, b, a, v, colors[i], 2)
        line(u, b, u, v, colors[4 - i], 2)
        line(a, v, u, v, colors[4 - i], 2)
    grain(
        x + 10,
        y + 10,
        w - 20,
        h - 20,
        ("#241b19" if metal else "#19191e")
        if cut
        else ("#59402c" if metal else "#464347"),
        13 if cut else 21,
    )


def bolt(x, y):
    circ(x, y, 8, black)
    circ(x, y - 1, 6, bronze)
    circ(x - 2, y - 3, 3, glint)
    line(x - 4, y + 3, x + 4, y - 4, black, 2)


def socket(x, y, rad):
    for i, c in enumerate(
        [black, glint, bronze, "#593725", black, "#343337", "#191519"]
    ):
        circ(x, y, rad - i * 3, c)
    for i in range(8):
        a = i * 0.7854
        u = x + round(math.cos(a) * (rad - 7))
        v = y + round(math.sin(a) * (rad - 7))
        circ(u, v, 4, black)
        circ(u - 1, v - 1, 3, glint)


def beast():
    # Cast tide wyrm finial, drawn at 68 x 84. Profile faces right.
    im = canvas(68, 84)
    d, p, e, b = r.pen(im)
    k = "#130f16"
    lo = "#523529"
    mid = "#99633c"
    hi = "#edb968"
    light = "#ffebac"

    def plate(col, *v):
        d.polygon(list(zip(v[::2], v[1::2])), col, k)

    plate(
        lo,
        6,
        80,
        13,
        61,
        3,
        66,
        12,
        45,
        2,
        47,
        12,
        32,
        2,
        23,
        18,
        25,
        7,
        3,
        28,
        17,
        30,
        3,
        38,
        19,
        48,
        22,
        53,
        32,
        65,
        37,
        62,
        46,
        47,
        45,
        57,
        52,
        47,
        57,
        35,
        49,
        28,
        54,
        31,
        68,
        43,
        76,
        47,
        81,
    )
    for x, y in [(16, 34), (11, 49), (11, 61), (15, 70)]:
        plate(mid, x - 7, y + 12, x + 3, y - 6, x + 14, y - 6, x + 3, y + 7)
        d.line((x - 5, y + 8, x + 4, y - 5, x + 11, y - 5), hi)
    plate(
        mid,
        13,
        35,
        22,
        28,
        10,
        6,
        33,
        23,
        31,
        7,
        41,
        24,
        47,
        23,
        50,
        32,
        63,
        38,
        60,
        43,
        45,
        41,
        36,
        36,
        26,
        46,
        30,
        34,
    )
    plate(hi, 14, 11, 34, 25, 43, 26, 30, 29)
    plate(lo, 32, 29, 48, 26, 43, 35)
    e("#ff4b16", 38, 29, 43, 32)
    b("#fff295", 40, 29, 41, 30)
    d.line((34, 23, 45, 22, 50, 33, 62, 38), light)
    d.line((32, 16, 36, 22), hi)
    d.line((14, 32, 26, 29, 23, 38), hi)
    e(k, 56, 37, 60, 39)
    p(light, 49, 42, 52, 42, 50, 47)
    p(light, 56, 43, 59, 43, 57, 46)
    d.line((34, 44, 46, 51, 54, 52), hi, 2)
    d.line((26, 46, 23, 56, 27, 69, 41, 77), hi, 2)
    for j in range(5):
        d.line((14 + j, 55 + 4 * j, 20 + j, 52 + 4 * j), mid, 2)
    return im


wyrm = beast()


def label(x, y, l, s=22, c=bone, f=typeface):
    t(x + 2, y + 3, l, s, black, f, "mm")
    t(x, y, l, s, c, f, "mm")


def foundation(j):
    bevel(232, 903, 1456, 142)
    bevel(246, 917, 1428, 114, True, True)
    for i, n in enumerate(["cup", "mug" if j else "right"]):
        x = 318 + i * 1284
        stamp(
            r.ui,
            wyrm if not i else ImageOps.mirror(wyrm),
            39 if not i else 1677,
            795,
            3,
        )
        socket(x, 953, 97)
        pic(n, x, 945, 3)
        bevel(x - 32, 1001, 64, 48, True)
        label(x, 1025, "QR"[i], 22)
        u = 550 + 820 * i
        label(u, 953, ["Blue cup", "Coral mug" if j else "Empty"][i], 25, glint)
        label(
            u,
            995,
            [
                "Left   ·   200 / 250 ml",
                "Right   ·   0 / 180 ml" if j else "Right   ·   Free",
            ][i],
            20,
            bone,
            "georgia",
        )
    bevel(715, 888, 490, 162)
    bevel(729, 902, 462, 134, False, True)
    for i, n in enumerate(r.needs):
        x = 789 + 86 * i
        pic(n, x, 953)
        b = 4
        for h in range(b):
            a = x - 28 + h * 15
            rect(a, 998, 13, 13, black)
            rect(a + 2, 1000, 9, 9, hot if h < r.values[i] else ash)
            line(a + 2, 1000, a + 10, 1000, glint if h < r.values[i] else "#858588")
    for x in (724, 1196):
        for y in (899, 1039):
            bolt(x, y)


def classic(j):
    bevel(42, 40, 396, 115)
    bevel(53, 51, 374, 93, True, True)
    socket(102, 97, 46)
    pic("dusk", 102, 97, 1)
    label(226, 77, "Day 12", 20, glint)
    label(226, 114, "17:42", 30)
    bevel(310, 65, 104, 66, True)
    label(362, 97, "Paused" if j == 2 else "2×", 19 if j == 2 else 24)
    if j != 2:
        foundation(j)
    if not j:
        return
    if j == 1:
        x = 1148
        y = 209
        w = 584
        h = 526
        bevel(x, y, w, h)
        bevel(x + 14, y + 14, w - 28, h - 28, True, True)
        socket(x + w // 2, y, 67)
        pic("rice", x + w // 2, y)
        label(1440, 323, "Kitchen table", 32, glint)
        label(1440, 372, "Rice ball    ·    1 of 4 places", 22, bone, "georgia")
        labels = [
            "Set down blue cup",
            "Set down coral mug",
            "Take rice ball   ·   Hands full",
        ]
        for i, l in enumerate(labels):
            b = 412 + 92 * i
            bevel(1193, b, 494, 78, not i, i == 2)
            pic(["cup", "mug", "rice"][i], 1238, b + 39, 1)
            label(1461, b + 39, l, 22, hot if i == 0 else pale if i == 2 else bone)
    else:
        x = 267
        y = 731
        w = 1386
        h = 295
        bevel(x, y, w, h)
        bevel(x + 15, y + 15, w - 30, h - 30, True, True)
        stamp(r.ui, wyrm, 109, 763, 3)
        stamp(r.ui, ImageOps.mirror(wyrm), 1607, 763, 3)
        bevel(314, 769, 224, 222, True)
        bevel(325, 780, 202, 200, False, True)
        stamp(r.ui, portrait(), 338, 790, 2)
        label(787, 810, "Aki", 35, glint)
        line(586, 847, 990, 847, bronze, 2)
        label(787, 893, "I could really use a drink.", 26, bone, "georgia")
        label(787, 961, "Esc    Leave conversation", 19, pale, "georgia")
        for i, l in enumerate(
            [
                "How are you?",
                "Hold hands   ·   Hands full",
                "Borrow your mug?",
                "See you!",
            ]
        ):
            b = 767 + 57 * i
            bevel(1034, b, 566, 55, not i, i == 1)
            label(1317, b + 27, l, 21, hot if not i else pale if i == 1 else bone)
    for a in (x + 12, x + w - 12):
        for b in (y + 12, y + h - 12):
            bolt(a, b)


if __name__ == "__main__":
    wyrm.save(out / "studies" / "tide-wyrm.png")
    for j, scene in enumerate(["lane", "in", "talk"]):
        board = I.new("RGB", (2480, 835), "#17181a")
        d = D.Draw(board)
        for i, draw in enumerate([book, classic]):
            r.start(scene)
            draw(j)
            im = r.save(["01-walk", "02-table", "03-conversation"][j], 4 + i)
            x = 32 + 1224 * i
            d.text((x, 34), families[i][3:], foil, r.font(serif, 51))
            d.text(
                (x + 1190, 66),
                ["Walking", "Kitchen table", "Conversation"][j],
                paper,
                r.font(it, 28),
                anchor="rm",
            )
            board.paste(im.resize((1192, 671), I.Resampling.LANCZOS), (x, 127))
        board.save(out / f"compare-{7 + j}.png")
