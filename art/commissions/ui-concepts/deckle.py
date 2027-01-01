"""Static paper and cloth studies. Reuses the Loose Leaves typography."""

import leaves as L
from leaves import *
from PIL import ImageChops

folder = out / "08-Marginalia" / "Torn Paper"
r.families.append("08-Marginalia/Torn Paper")


def edge(n, rng, amount):
    # Straight grain with short fibre breaks and occasional longer tears.
    knots = [rng.uniform(-1, 1) for _ in range(n // 28 + 2)]
    cuts = [
        (rng.randrange(n), rng.randrange(5, 20), rng.uniform(3, 10))
        for _ in range(1 + n // 140)
    ]
    for i in range(n):
        k, u = divmod(i, 28)
        v = knots[k] + (knots[k + 1] - knots[k]) * u / 28
        notch = max(d * max(0, 1 - abs(i - a) / b) for a, b, d in cuts)
        yield max(0, round(amount * (5 + v * 3 + notch + rng.uniform(-2, 2))))


def mask_for(w, h, seed, amount=1, holes=False):
    m = I.new("L", (w, h), 255)
    p = D.Draw(m)
    rng = random.Random(seed)
    for side in range(4):
        n = h if side % 2 else w
        for i, v in enumerate(edge(n, rng, amount)):
            p.line(
                [
                    (i, 0, i, v),
                    (0, i, v, i),
                    (i, h - 1, i, h - 1 - v),
                    (w - 1, i, w - 1 - v, i),
                ][side],
                0,
            )
    for x, a in ((0, 1), (w - 1, -1)):
        for y, b in ((0, 1), (h - 1, -1)):
            z = rng.randint(14, 33)
            p.polygon(
                [
                    (x, y),
                    (x + a * z, y),
                    (x + a * int(z * 0.43), y + b * int(z * 0.33)),
                    (x, y + b * rng.randint(15, 28)),
                ],
                0,
            )
    if holes:
        for i in range(23, w - 10, 33):
            p.ellipse((i - 5, 14, i + 5, 25), 0)
            p.polygon(
                [(i - 4, 0), (i + 3, 0), (i + rng.randint(-3, 1), 19), (i - 2, 17)], 0
            )
    return m


def stock(x, y, w, h, c=paper, holes=False, amount=1, shadow=True):
    seed = x * 119 + y * 7 + w
    m = mask_for(w, h, seed, amount, holes)
    if shadow:
        q = canvas(w + 44, h + 44)
        q.paste("#1c100bd5", (22, 22, w + 22, h + 22), m)
        r.ui.alpha_composite(q.filter(ImageFilter.GaussianBlur(6)), (x - 19, y - 15))
    old = r.ui.crop((x, y, x + w, y + h))
    grain(x, y, w, h, c, 10 if c == paper else 7, c == pine)
    q = r.ui.crop((x, y, x + w, y + h))
    rim = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(5)))
    q.paste(
        "#fff7de" if c == paper else "#937e53" if c == pine else "#cea470",
        (0, 0, w, h),
        rim,
    )
    r.ui.paste(I.composite(q, old, m), (x, y))


def scrap(x, y, w, h, torn=False):
    stock(x - 4, y + 4, w + 6, h, "#caa66d", False, 0.85)
    stock(x - 5, y - 4, w + 10, h + 10, holes=torn, shadow=False)
    if torn:
        line(x + 39, y + 32, x + 39, y + h - 17, "#cb9180", 1)


def clock(paused=False):
    stock(37, 32, 396, 126, pine)
    stock(48, 39, 377, 109, shadow=False)
    ribbon(78, 29, 56, 132, "XII")
    t(152, 76, "DAY  TWELVE", 17, rubric, bold)
    t(152, 112, "17:42", 33, pine, bold)
    etching(r.icons["dusk"], 278, 68, 50, 50)
    t(367, 96, "Paused" if paused else "2×", 21, brown, it, "mm")


def hud(full=False):
    clock()
    stock(1519, 37, 361, 91, pine)
    sprig(1588, 86, 0.59)
    t(1649, 85, "Growing thirsty", 24, paper, it)
    for i, n in enumerate(["cup", "mug" if full else "right"]):
        x = 40 + 1400 * i
        stock(x, 918, 441, 122, pine)
        stock(x + 7, 909, 425, 121, shadow=False)
        ribbon(x + 33, 902, 48, 145, "QR"[i])
        etching(r.icons[n], x + 95, 936, 64, 64)
        t(
            x + 172,
            952,
            [
                "Left   /   Blue cup",
                "Right   /   Coral mug" if full else "Right   /   Empty",
            ][i],
            23,
            pine,
            bold,
        )
        t(
            x + 172,
            990,
            ["200 of 250 ml", "0 of 180 ml" if full else "Available"][i],
            21,
            rubric,
            it,
        )


def worn_book(x, y, w, h):
    m = x + w // 2
    stock(x - 26, y - 20, w + 52, h + 58, pine, amount=0.5)
    for i, c in enumerate(["#a7845a", "#d4b47e", "#e4cda2", "#c6a371"]):
        stock(
            x - 11 + i * 3,
            y + 15 - i * 4,
            w + 22 - i * 6,
            h + 7,
            c,
            amount=0.65,
            shadow=False,
        )
    stock(x, y, w, h, shadow=False)
    for j in range(-65, 66):
        f = math.exp(-abs(j) / 16)
        line(
            m + j,
            y + 11,
            m + j,
            y + h - 7,
            tuple(int(v - f * (85 if j <= 0 else 58)) for v in (246, 234, 203)),
            1,
        )
    ribbon(m + 42, y - 17, 44, 101, "")
    for a in (m - 350, m + 350):
        t(a, y + h - 29, "24" if a < m else "25", 18, brown, serif, "mm")
        line(a - 58, y + h - 30, a - 22, y + h - 30, ochre, 1)
        line(a + 22, y + h - 30, a + 58, y + h - 30, ochre, 1)


def silk(*args, **kwargs):
    base = r.ui
    r.ui = canvas()
    r.d = D.Draw(r.ui)
    flag(*args, **kwargs)
    base.alpha_composite(r.ui)
    r.ui = base
    r.d = D.Draw(base)


def main():
    L.slip = scrap
    L.spread = worn_book
    L.flag = silk
    for i, (name, scene) in enumerate(
        [
            ("walk", "lane"),
            ("prompt", "intable"),
            ("table", "in"),
            ("pour", "insink"),
            ("talk", "talk"),
            ("feedback", "lane"),
            ("sound", "evening"),
            ("controls", "evening"),
        ]
    ):
        r.start(scene)
        if i in [0, 1, 2, 3, 5]:
            hud(i in [2, 3])
        if i == 1:
            # Empty hands before picking up either cup.
            r.ui.paste((0, 0, 0, 0), (0, 875, 520, 1080))
            stock(40, 918, 441, 122, pine)
            stock(47, 909, 425, 121, shadow=False)
            ribbon(73, 902, 48, 145, "Q")
            etching(r.icons["hand"], 135, 936, 64, 64)
            t(212, 952, "Left   /   Empty", 23, pine, bold)
            t(212, 990, "Available", 21, rubric, it)
            scrap(972, 433, 290, 83)
            ribbon(999, 422, 43, 106, "E")
            t(1065, 477, "Kitchen table", 24, pine, bold)
        elif i == 2:
            L.combined()
        elif i == 3:
            L.pour()
        elif i == 4:
            L.chat()
            r.ui.paste((0, 0, 0, 0), (0, 0, 500, 198))
            clock(True)
        elif i == 5:
            scrap(710, 908, 500, 106)
            etching(r.icons["drop"], 732, 927, 62, 62)
            t(819, 948, "You drank 50 ml.", 25, pine, bold)
            t(819, 983, "200 ml left in the blue cup.", 21, rubric, it)
            sprig(1131, 951, 0.58, ochre)
        elif i >= 6:
            L.settings(i == 7)
        r.save(f"{i + 1:02}-{name}", len(r.families) - 1)
    board = I.new("RGB", (1800, 1100), "#163a34")
    d = D.Draw(board)
    d.text((55, 41), "Marginalia   /   Torn paper", foil, r.font(serif, 45))
    for j, (file, box, xy) in enumerate(
        [
            ("01-walk", (5, 5, 495, 192), (51, 140)),
            ("01-walk", (1488, 5, 1920, 162), (613, 154)),
            ("02-prompt", (937, 394, 1306, 561), (1244, 149)),
            ("03-table", (995, 210, 1565, 715), (52, 358)),
            ("05-talk", (1016, 620, 1616, 1030), (649, 380)),
            ("01-walk", (0, 878, 505, 1078), (1260, 380)),
            ("03-table", (1405, 878, 1910, 1078), (1260, 601)),
            ("05-talk", (212, 747, 1040, 1007), (52, 829)),
            ("06-feedback", (675, 875, 1245, 1056), (991, 858)),
        ]
    ):
        board.paste(I.open(folder / (file + ".png")).crop(box), xy)
    board.save(folder / "details.png")


if __name__ == "__main__":
    main()
