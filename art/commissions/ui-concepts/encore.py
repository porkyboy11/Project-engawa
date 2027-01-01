"""Three more readings of the same afternoon. Run after render.py."""

import render as r
from render import (
    I,
    D,
    canvas,
    out,
    stamp,
    t,
    pic,
    line,
    rect,
    circ,
    cream,
    ink,
    S,
    B,
    P,
    math,
    portrait,
)

new = ["05-Afterglow", "06-Starweave", "07-Pocket Tide"]
r.families.extend(new)
snow = "#fff8f1"
rose = "#ffb7bc"
wine = "#342139"
iris = "#653851"
replies = ["How are you?", "Hold hands", "Borrow your mug?", "See you!"]


def illustration():
    # Aki: paths in a 500 by 600 coordinate space. A segment with six
    # coordinates is a cubic curve from the previous point.
    im = canvas(1500, 1800)
    d = D.Draw(im)
    k = "#291d32"

    def path(fill, *pts, stroke=None, w=2):
        a = []
        for seg in pts:
            if len(seg) == 2:
                a.append(seg)
                continue
            x, y = a[-1]
            u, v, b, c, h, j = seg
            for i in range(1, 33):
                s = i / 32
                q = 1 - s
                a.append(
                    (
                        q**3 * x + 3 * q * q * s * u + 3 * q * s * s * b + s**3 * h,
                        q**3 * y + 3 * q * q * s * v + 3 * q * s * s * c + s**3 * j,
                    )
                )
        a = [(round(x * 3), round(y * 3)) for x, y in a]
        if fill:
            d.polygon(a, fill)
        if stroke:
            d.line(a + ([a[0]] if fill else []), stroke, 3 * w, joint="curve")

    def oval(x, y, rx, ry, c):
        d.ellipse(((x - rx) * 3, (y - ry) * 3, (x + rx) * 3, (y + ry) * 3), c)

    hair = "#30283e"
    sun = "#ffdbb8"
    shade = "#e99582"
    silk = "#30797e"
    path(
        hair,
        (117, 145),
        (95, 234, 129, 273, 108, 301),
        (139, 279),
        (147, 325),
        (183, 288),
        (256, 323),
        (335, 294),
        (354, 311),
        (359, 264),
        (385, 277),
        (363, 248, 403, 139, 345, 111),
        stroke=k,
    )
    path(
        sun,
        (188, 272),
        (193, 363),
        (120, 393),
        (246, 529),
        (379, 389),
        (296, 355),
        (300, 277),
        stroke=k,
    )
    path("#be6968", (188, 292), (192, 373), (214, 396), (299, 336), (300, 273))
    path(
        snow,
        (208, 420),
        (280, 438),
        (324, 405),
        (366, 600),
        (120, 600),
        (154, 399),
        stroke=k,
    )
    path(
        silk,
        (1, 600),
        (26, 484),
        (33, 430, 44, 422, 86, 405),
        (179, 363),
        (263, 501),
        (306, 365),
        (434, 415),
        (480, 431, 465, 487, 499, 600),
        stroke=k,
        w=4,
    )
    path("#1c4659", (25, 600), (66, 467), (59, 534), (82, 508), (75, 600))
    path("#1c4659", (408, 600), (421, 473), (440, 537), (439, 513), (469, 600))
    path("#67b7a6", (33, 464), (47, 418), (163, 374), (123, 414), (55, 433))
    path("#67b7a6", (364, 399), (442, 423), (455, 450), (427, 432))
    path(
        "#19465b",
        (105, 412),
        (177, 357),
        (265, 494),
        (305, 355),
        (397, 414),
        (354, 404),
        (319, 508),
        (273, 517),
        (276, 600),
        (251, 600),
        (244, 514),
        (158, 492),
    )
    path(
        "#fff0cc",
        (134, 372),
        (185, 334),
        (192, 369, 239, 415, 263, 493),
        (211, 448),
        (171, 472),
        stroke=k,
        w=3,
    )
    path(
        "#fff0cc",
        (296, 346),
        (349, 378),
        (330, 471),
        (298, 444),
        (263, 493),
        (269, 428, 297, 403, 296, 346),
        stroke=k,
        w=3,
    )
    path("#d7a694", (134, 372), (182, 348), (208, 396), (173, 371), (172, 441))
    path("#d7a694", (303, 369), (340, 382), (324, 423), (322, 390))
    for y in (526, 578):
        oval(263, y, 6, 6, "#efc980")
        oval(261, y - 2, 2, 2, snow)
    for x in (136, 352):
        oval(x, 226, 27, 39, k)
        oval(x, 226, 25, 36, shade)
        oval(x, 221, 20, 29, sun)
        oval(x, 223, 14, 18, "#c36965")
    path(
        sun,
        (139, 140),
        (154, 257),
        (159, 295, 219, 343, 262, 350),
        (286, 351, 335, 294, 342, 261),
        (359, 145),
        (287, 68),
        (175, 84),
        stroke=k,
        w=3,
    )
    path(
        shade,
        (141, 145),
        (158, 255),
        (181, 291, 226, 337, 262, 348),
        (206, 329, 162, 282, 154, 258),
        (139, 177),
        (161, 210),
        (175, 150),
        (194, 188),
        (228, 142),
        (269, 194),
        (266, 150),
        (318, 179),
        (339, 232),
        (357, 151),
        (287, 85),
    )
    for x in (210, 301):
        right = x > 250
        w = 25 if right else 32
        path(
            "#fff9eb",
            (x - w, 217),
            (x - w + 8, 197, x + w - 15, 192, x + w, 211),
            (x + w - 6, 231, x - w + 9, 234, x - w, 217),
        )
        oval(x + 4, 214, 14, 16, k)
        oval(x + 4, 217, 12, 12, "#925449")
        oval(x + 4, 213, 8, 12, k)
        oval(x + 7, 225, 5, 2, "#ffbe77")
        oval(x - 2, 208, 4, 4, "white")
        oval(x + 12, 218, 2, 2, "white")
        path(
            k,
            (x - w - 5, 211),
            (x - w + 9, 193, x + w - 11, 188, x + w + 3, 213),
            (x + w - 17, 198, x - w + 11, 199, x - w, 219),
        )
        path(
            None,
            (x - 12, 230),
            (x, 232, x + 12, 231, x + 19, 227),
            stroke="#b26261",
            w=1,
        )
        path(
            hair,
            (x - w - 4, 185),
            (x - w + 5, 168, x + 6, 173, x + w, 184),
            (x + 15, 186),
            (x - 15, 178),
        )
        for j in range(4):
            path(
                None,
                (x - 20 + j * 6, 244),
                (x - 24 + j * 6, 250),
                stroke="#ed9f8b",
                w=1,
            )
    path(shade, (266, 218), (261, 256), (274, 255), (266, 260), (256, 255))
    path(None, (236, 290), (246, 286, 268, 286, 281, 290), stroke="#8a4147")
    path(None, (248, 297), (262, 298), stroke="#e8a08c")
    path(
        hair,
        (131, 218),
        (110, 193),
        (88, 211),
        (105, 165),
        (78, 178),
        (99, 142, 89, 75, 183, 50),
        (149, 46),
        (199, 25, 223, 39, 245, 41),
        (272, 14),
        (264, 37),
        (332, 16, 413, 107, 382, 177),
        (402, 206),
        (368, 189),
        (349, 248),
        (335, 154),
        (309, 115),
        (321, 166),
        (282, 146, 273, 113, 259, 110),
        (269, 171),
        (221, 148),
        (203, 116),
        (212, 156, 181, 165, 167, 190),
        (172, 143),
        (148, 193),
        (153, 230),
        stroke=k,
        w=4,
    )
    path(
        "#514057",
        (98, 157),
        (124, 66, 204, 41, 247, 58),
        (181, 61, 160, 122, 132, 137),
        (156, 85),
        (125, 131),
    )
    path(
        "#514057",
        (175, 141),
        (205, 46, 245, 63, 255, 80),
        (207, 62, 260, 126, 251, 142),
        (215, 124),
        (206, 92),
    )
    path(
        "#514057",
        (249, 58),
        (332, 23, 381, 122, 376, 162),
        (353, 113),
        (353, 139),
        (306, 65, 305, 69, 249, 58),
    )
    for x, y in [
        (120, 114),
        (145, 98),
        (176, 95),
        (200, 83),
        (277, 70),
        (313, 86),
        (341, 107),
    ]:
        path(
            "#866074",
            (x, y),
            (x + 18, y - 9),
            (x + 11, y + 1),
            (x + 14, y + 2),
            (x - 4, y + 6),
        )
    for a in [
        (100, 136, 84, 87, 192, 42),
        (244, 11, 290, 23, 314, 47),
        (380, 106, 402, 170, 383, 207),
        (137, 141, 134, 219, 119, 234),
    ]:
        path(None, (a[0], a[1] + 22), a, stroke=hair)
    path(None, (93, 164), (120, 95, 121, 75, 186, 52), stroke="#ffc29e", w=3)
    path(None, (264, 41), (319, 23, 359, 69, 373, 99), stroke="#ffc29e", w=3)
    return im.resize((750, 900), I.Resampling.LANCZOS)


def fade(y, h, flip=False):
    layer = canvas(1920, h)
    pen = D.Draw(layer)
    for j in range(h):
        pen.line(
            (0, j, 1919, j),
            (29, 16, 43, int(235 * ((h - j if flip else j) / h) ** 1.1)),
        )
    r.ui.alpha_composite(layer, (0, y))


def petal(x, y, s):
    r.d.polygon(
        [
            (x - s, y),
            (x - s // 4, y - s // 2),
            (x + s, y - s // 3),
            (x + s // 2, y),
            (x + s, y + s // 5),
            (x, y + s // 2),
        ],
        rose,
    )


def novel(j):
    fade(0, 208, True)
    t(75, 66, "Day 12", 29, snow, "georgiai")
    line(197, 49, 197, 83, rose)
    t(226, 65, "17:42", 36, snow, P)
    pic("dusk", 361, 66, 1)
    t(398, 67, "Paused" if j == 2 else "2×", 23, rose, B)
    if j == 2:
        stamp(r.ui, aki, 925, 34)
        fade(597, 483)
        rect(0, 758, 1920, 322, "#261932ef")
        line(0, 758, 1920, 758, rose)
        r.d.polygon([(161, 706), (513, 706), (476, 788), (124, 788)], iris)
        t(319, 746, "Aki", 44, snow, "georgiai", "mm")
        petal(167, 735, 15)
        petal(462, 761, 10)
        t(171, 886, "“I could really use a drink.”", 48, snow, P)
        t(175, 1010, "Esc    Leave conversation", 22, rose)
        t(1823, 64, "Conversation history", 23, snow, S, "rm")
    else:
        fade(718, 362)
        t(1846, 67, "I’m getting thirsty.", 27, snow, "georgiai", "rm")
        for i, n in enumerate(["cup", "mug" if j else "right"]):
            x = 72 + 1390 * i
            line(x, 950, x + 380, 950, rose)
            petal(x + 380, 950, 10)
            pic(n, x + 33, 999)
            t(
                x + 83,
                924,
                ["Q    /    LEFT HAND", "R    /    RIGHT HAND"][i],
                18,
                rose,
                B,
            )
            t(x + 83, 994, ["Blue cup", "Coral mug" if j else "Empty"][i], 29, snow, P)
            t(x + 379, 996, ["200 ml", "0 ml" if j else "Free"][i], 22, rose, S, "rm")
        if not j:
            return
        fade(581, 293)
        rect(0, 775, 1920, 130, "#281932ed")
        t(102, 817, "Kitchen table", 30, rose, "georgiai")
        t(102, 868, "There’s a rice ball here. Both my hands are full.", 32, snow, P)
    for i, l in enumerate(
        replies
        if j == 2
        else [
            "Set down the blue cup",
            "Set down the coral mug",
            "Take rice ball   ·   Hands full",
        ]
    ):
        x = 1134 - i * 16
        y = (718 if j == 2 else 665) + i * 78
        on = i == 0
        r.d.polygon(
            [(x + 30, y), (x + 674, y), (x + 645, y + 64), (x, y + 64)],
            snow if on else wine,
            rose,
            width=2,
        )
        t(
            x + 332,
            y + 32,
            l + ("   ·   Hands full" if j == 2 and i == 1 else ""),
            25,
            iris if on else rose if "full" in l or l == "Hold hands" else snow,
            P,
            "mm",
        )
        petal(x + 53, y + 32, 15) if on else None
    for x, y, s in [
        (1026, 680, 18),
        (918, 729, 10),
        (1763, 650, 17),
        (1834, 509, 12),
        (1792, 576, 8),
    ]:
        petal(x, y, s)


brass = "#eac17c"
pearl = "#fff1be"
abyss = "#101b2c"
jade = "#54dfcf"
sea = "#174454"


def gem(x, y, s, c=jade):
    for rad, col in [(s + 3, abyss), (s + 1, brass), (s - 2, c)]:
        r.d.polygon([(x, y - rad), (x + rad, y), (x, y + rad), (x - rad, y)], col)
    r.d.polygon([(x, y - s + 2), (x, y), (x - s + 2, y)], snow)
    r.d.polygon([(x, y + s - 2), (x, y), (x + s - 2, y)], sea)


def frame(x, y, w, h, active=False):
    for q, col in [
        (0, abyss),
        (3, brass),
        (5, sea),
        (10, "#957449"),
        (11, sea if active else abyss),
    ]:
        a = x + q
        b = y + q
        u = x + w - q
        v = y + h - q
        z = 26 - q // 2
        r.d.polygon(
            [
                (a + z, b),
                (u - z, b),
                (u, b + z),
                (u, v - z),
                (u - z, v),
                (a + z, v),
                (a, v - z),
                (a, b + z),
            ],
            col,
        )
    for a, dx in [(x, 1), (x + w, -1)]:
        for b, dy in [(y, 1), (y + h, -1)]:
            r.d.line(
                [
                    (a + dx * 6, b + dy * 37),
                    (a + dx * 28, b + dy * 15),
                    (a + dx * 75, b + dy * 6),
                ],
                pearl,
                2,
            )
            gem(a + dx * 15, b + dy * 15, 7)


def halo(x, y, radius):
    for rad, col in [
        (radius + 8, abyss),
        (radius + 5, brass),
        (radius, sea),
        (radius - 8, abyss),
    ]:
        circ(x, y, rad, col)
    for i in range(32):
        a = i * math.pi / 16
        u, v = math.cos(a), math.sin(a)
        length = radius - (14 if i % 4 else 25)
        line(x + u * length, y + v * length, x + u * radius, y + v * radius, brass, 2)
        if i % 8 == 0:
            gem(round(x + u * radius), round(y + v * radius), 10)


def wings(x, y):
    for sign in [-1, 1]:
        for j in range(4):
            a = x + sign * (141 - 20 * j)
            b = y - 48 + 24 * j
            r.d.polygon(
                [(x, y + 20), (a, b), (a - sign * 20, b + 24), (x + sign * 32, y + 40)],
                abyss,
                brass,
                width=3,
            )
            line(x, y + 27, a - sign * 15, b + 12, jade, 2)


def fantasy(j):
    frame(682, 40, 556, 90)
    wings(960, 78)
    halo(960, 84, 52)
    pic("dusk", 960, 83)
    t(758, 83, "Day 12", 26, pearl, F, "mm")
    t(1162, 83, "17:42", 27, pearl, F, "mm")
    frame(895, 144, 130, 58)
    t(960, 173, "Paused" if j == 2 else "2×", 21, pearl, B, "mm")
    if j == 2:
        frame(480, 748, 1004, 250)
        wings(480, 844)
        halo(480, 864, 125)
        stamp(r.ui, portrait(), 392, 774, 2)
        t(680, 817, "Aki", 42, pearl, F)
        line(678, 854, 1401, 854, brass)
        gem(1400, 854, 10)
        t(681, 907, "I could really use a drink.", 37, snow, "constani")
        x, y = 1216, 286
    else:
        for i, n in enumerate(r.needs):
            x = 822 + i * 69
            circ(x, 998, 32, abyss, brass, 2)
            pic(n, x, 997, 1)
            for h in range(r.values[i]):
                gem(x - 10 + h * 20, 1030, 7)
        for i, n in enumerate(["cup", "mug" if j else "right"]):
            x = 85 + i * 1394
            frame(x, 912, 356, 111, i == 0)
            halo(x + 40, 966, 68)
            pic(n, x + 40, 966, 2)
            t(
                x + 126,
                949,
                ["Blue cup", "Coral mug" if j else "Empty"][i],
                28,
                pearl,
                F,
            )
            t(
                x + 126,
                986,
                [
                    "Q   Left   ·   200 ml",
                    "R   Right   ·   0 ml" if j else "R   Right   ·   Free",
                ][i],
                20,
                jade,
                S,
            )
        if not j:
            return
        x, y = 1165, 406
        frame(x - 50, 252, 590, 553)
        wings(x + 245, 234)
        halo(x + 245, 236, 67)
        pic("rice", x + 245, 236)
        t(x + 245, 355, "Kitchen table", 36, pearl, F, "mm")
        t(x + 245, 741, "Rice ball    /    1 of 4 places", 23, jade, F, "mm")
    for i, l in enumerate(
        replies
        if j == 2
        else [
            "Set down blue cup",
            "Set down coral mug",
            "Take rice ball   ·   Hands full",
        ]
    ):
        b = y + 94 * i
        frame(x, b, 490, 80, i == 0)
        t(
            x + 245,
            b + 40,
            l + ("   ·   Hands full" if l == "Hold hands" else ""),
            26,
            jade if not i else pearl,
            F,
            "mm",
        )
        if not i:
            gem(x, b + 40, 18)
            gem(x + 490, b + 40, 18)


F = "constan"
grape = "#332e52"
purple = "#6552bd"
milk = "#fffaff"
blush = "#ffb8c6"
aqua = "#a2efdc"
lilac = "#e7dffd"


def pill(x, y, w, h, c=milk, radius=40):
    rect(x + 2, y + 6, w, h, "#29184254", radius)
    rect(x, y, w, h, c, radius)


def seal(x, y):
    circ(x, y, 36, snow, grape, 3)
    for side in [-1, 1]:
        circ(x + side * 15, y - 4, 4, grape)
        circ(x + side * 21, y + 6, 5, blush)
        line(x + side * 23, y + 4, x + side * 42, y + 1, grape, 2)
        line(x + side * 23, y + 9, x + side * 40, y + 14, grape, 2)
        r.d.arc((x - 8 + side * 7, y - 3, x + 8 + side * 7, y + 12), 0, 180, grape, 2)
    circ(x, y + 1, 4, grape)


def phone(j):
    pill(50, 46, 407, 83)
    pic("dusk", 99, 88)
    t(152, 86, "17:42", 32, grape, B)
    t(255, 88, "Day 12", 22, grape, B)
    rect(346, 61, 92, 52, grape, 25)
    t(392, 87, "Paused" if j == 2 else "2×", 20, milk, B, "mm")
    if j != 2:
        pill(47, 914, 792, 121, grape, 54)
        for i, n in enumerate(["cup", "mug" if j else "right"]):
            x = 60 + i * 385
            rect(x, 926, 378, 97, aqua if not i else milk, 43)
            rect(x + 18, 939, 72, 72, milk if not i else lilac, 28)
            pic(n, x + 54, 974)
            t(
                x + 106,
                954,
                ["Blue cup", "Coral mug" if j else "Empty"][i],
                25,
                grape,
                B,
            )
            t(
                x + 106,
                993,
                [
                    "Left  ·  200 / 250 ml",
                    "Right  ·  0 / 180 ml" if j else "Right  ·  Available",
                ][i],
                19,
                grape,
            )
            circ(x + 337, 975, 24, grape)
            t(x + 337, 974, "QR"[i], 20, milk, B, "mm")
        if not j:
            pill(1452, 45, 419, 145)
            seal(1522, 114)
            t(1582, 83, "Getting thirsty", 24, grape, B)
            for i, n in enumerate(r.needs):
                x = 1603 + i * 54
                circ(x, 140, 23, [lilac, aqua, blush, "#ffe8bb", lilac][i])
                pic(n, x, 140, 1)
            pill(1737, 911, 134, 121, purple, 46)
            seal(1804, 961)
            rect(1779, 1011, 50, 5, milk, 2)
            return
    x = 1341
    y = 73
    rect(x - 10, y - 10, 530, 951, grape, 67)
    rect(x, y, 510, 931, "#f6f1ff", 59)
    rect(x + 185, y + 16, 140, 28, grape, 15)
    t(x + 46, 105, "17:42", 18, grape, B)
    rect(x + 410, 99, 42, 15, grape, 5)
    rect(x + 413, 102, 30, 9, aqua, 3)
    rect(x + 156, 981, 198, 7, grape, 4)
    t(x + 40, 170, "‹", 48, grape, B)
    t(x + 254, 172, "Nearby" if j == 1 else "Talking nearby", 23, grape, B, "mm")
    seal(x + 446, 171)
    if j == 1:
        rect(x + 24, 234, 462, 308, aqua, 43)
        pic("rice", x + 252, 334, 5)
        t(x + 254, 440, "Kitchen table", 36, grape, B, "mm")
        t(x + 254, 492, "Rice ball    ·    1 of 4 places", 22, grape, S, "mm")
        t(x + 37, 589, "Set something down", 26, grape, B)
        for i, l in enumerate(["Blue cup", "Coral mug"]):
            y = 630 + i * 101
            rect(x + 26, y, 458, 88, purple if not i else lilac, 31)
            pic(["cup", "mug"][i], x + 78, y + 43)
            t(x + 136, y + 42, l, 25, milk if not i else grape, B)
            t(
                x + 448,
                y + 43,
                ["Q   Left", "R   Right"][i],
                20,
                milk if not i else grape,
                B,
                "rm",
            )
        rect(x + 26, 856, 458, 88, "#ffdee5", 31)
        t(x + 255, 899, "Take rice ball   ·   Hands full", 22, grape, B, "mm")
    else:
        rect(x + 25, 231, 460, 235, blush, 48)
        circ(x + 253, 328, 80, milk)
        stamp(r.ui, portrait("aki", True), x + 165, 236, 2)
        t(x + 253, 434, "Aki", 29, grape, B, "mm")
        rect(x + 28, 487, 396, 78, milk, 30)
        rect(x + 28, 525, 40, 40, milk)
        t(x + 53, 525, "I could really use a drink.", 25, grape, S)
        t(x + 459, 613, "Reply", 21, purple, B, "rm")
        for i, l in enumerate(replies):
            y = 646 + 79 * i
            w = [250, 395, 287, 184][i]
            rect(x + 474 - w, y, w, 63, purple if not i else lilac, 32)
            t(
                x + 474 - w // 2,
                y + 30,
                l + ("   ·   Hands full" if i == 1 else ""),
                22,
                milk if not i else grape,
                B,
                "mm",
            )


if __name__ == "__main__":
    aki = illustration()
    aki.save(out / "studies" / "aki-afterglow.png")
    for j, scene in enumerate(["lane", "in", "talk"]):
        board = I.new("RGB", (2240, 1510), "#16142a")
        d = D.Draw(board)
        for i, draw in enumerate([novel, fantasy, phone]):
            r.start(scene)
            draw(j)
            im = r.save(["01-walk", "02-table", "03-conversation"][j], i + 4)
            y = 45 + i * 482
            board.paste(im.resize((800, 450), I.Resampling.LANCZOS), (40, y))
            d.text((890, y + 41), new[i][3:], cream, r.font(F, 52))
            d.text(
                (890, y + 124),
                ["Visual novel", "High fantasy", "Smartphone"][i],
                rose,
                r.font(B, 26),
            )
            x0, y0 = [
                [(0, 874), (20, 873), (30, 874)],
                [(1040, 611), (1092, 221), (1315, 308)],
                [(1055, 675), (1160, 257), (1320, 435)],
            ][j][i]
            cw, ch = [
                [(500, 206), (499, 207), (830, 190)],
                [(814, 375), (654, 590), (591, 680)],
                [(778, 375), (590, 434), (580, 560)],
            ][j][i]
            crop = im.crop((x0, y0, x0 + cw, y0 + ch))
            crop.thumbnail((880, 440))
            board.paste(crop, (1755 - crop.width // 2, y + 225 - crop.height // 2))
        board.save(out / f"compare-{j + 4}.png")
