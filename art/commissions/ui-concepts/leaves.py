"""Marginalia, second printing. New sheets alongside the original spreads."""

from folio import *
from PIL import ImageFilter

folder = out / "08-Marginalia" / "Loose Leaves"
r.families.append("08-Marginalia/Loose Leaves")
white = "#fff5d7"
faint = "#cbb48b"
wine = "#792c31"


def slip(x, y, w, h, torn=False):
    mask = I.new("L", (w, h), 255)
    pen = D.Draw(mask)
    rng = random.Random(17)
    if torn:
        for i in range(w):
            depth = int(6 + 3 * math.sin(i * 0.09) + rng.randrange(5))
            pen.line((i, 0, i, depth), 0)
        for i in range(22, w - 5, 33):
            pen.ellipse((i - 5, 13, i + 5, 24), 0)
            if rng.random() < 0.78:
                pen.polygon([(i - 4, 0), (i + 2, 0), (i + 1, 18), (i - 2, 19)], 0)
    else:
        for i in range(w):
            pen.line((i, h - 1, i, h - 1 - rng.randrange(4)), 0)
    shade = canvas()
    shade.paste("#1f100cc0", (x + 4, y + 9, x + w + 4, y + h + 9), mask)
    r.ui.alpha_composite(shade.filter(ImageFilter.GaussianBlur(7)))
    old = r.ui.crop((x, y, x + w, y + h))
    grain(x, y, w, h, paper, 8)
    r.ui.paste(old, (x, y), ImageOps.invert(mask))
    if not torn:
        line(x + 8, y + 8, x + w - 9, y + 8, ochre, 1)
        line(x + 8, y + h - 12, x + w - 9, y + h - 12, ochre, 1)
    else:
        line(x + 42, y + 32, x + 42, y + h - 7, "#ce8a79", 1)


def flag(x, y, w, key, label, active=False, disabled=False):
    h = 57
    w += 20 if active else 0
    c = "#aa3936" if active else "#713237" if not disabled else "#574c43"
    for dx, dy, color in [(3, 5, "#26140f84"), (0, 0, c)]:
        a = x + dx
        b = y + dy
        r.d.polygon(
            [(a, b), (a + w, b), (a + w - 20, b + h // 2), (a + w, b + h), (a, b + h)],
            color,
        )
    for b in [y + 5, y + h - 5]:
        line(x + 4, b, x + w - 10, b, "#e6aa81" if active else "#b47f6f", 1)
    line(x + 55, y + 11, x + 55, y + 46, "#db9877", 1)
    t(x + 28, y + 29, key, 22, foil, bold, "mm")
    t(x + 73, y + 29, label, 23, white, bold if active else serif, limit=w - 104)
    if active:
        t(x + w - 43, y + 28, "›", 32, white, bold, "mm")


def hud(full=True):
    book(0)
    if full:
        # Reuse the original left binding and mirror its placement on the right.
        cover(1457, 918, 416, 108)
        grain(1472, 933, 386, 78, paper)
        ribbon(1485, 916, 48, 120, "R")
        etching(r.icons["mug"], 1543, 939, 64, 64)
        t(1622, 957, "Right   /   Coral mug", 23, brown, bold, "lm")
        t(1622, 991, "0 of 180 ml", 21, rubric, it)


def note():
    x = 1050
    y = 256
    slip(x, y, 447, 461, True)
    etching(r.icons["rice"], 1406, 299, 68, 68)
    t(1116, 339, "Kitchen table", 35, pine, bold)
    t(1117, 391, "Rice ball   ·   1 of 4 places", 23, brown, it)
    for i, l in enumerate(
        ["Set down blue cup", "Set down coral mug", "Take rice ball"]
    ):
        b = 463 + 66 * i
        line(x + 6, b + 27, x + 440, b + 27, faint, 1)
        t(1071, b, ["Q", "R", "–"][i], 19, rubric, bold, "mm")
        t(1118, b, l, 24, rubric if not i else brown, bold if not i else serif)
    t(1117, 656, "Both hands are full.", 23, rubric, it)
    sprig(1417, 670, 0.63, ochre)
    ribbon(1461, 428, 24, 69, "")


def ribbons():
    slip(1070, 296, 387, 351)
    etching(r.icons["rice"], 1084, 313, 68, 68)
    t(1168, 336, "Kitchen table", 29, pine, bold)
    t(1168, 371, "Rice ball   ·   1 of 4 places", 20, brown, it)
    for i, (k, l) in enumerate(
        [
            ("Q", "Set down blue cup"),
            ("R", "Set down coral mug"),
            ("–", "Take rice ball"),
        ]
    ):
        flag(1058, 403 + 66 * i, 420, k, l, i == 0, i == 2)
    t(1263, 621, "Both hands are full.", 21, rubric, it, "mm")


def marker(x, y, w, labels, selected=0):
    for i, (k, l) in enumerate(labels):
        b = y + i * 62
        if i == selected:
            flag(x - 15, b, w + 7, k, l, True)
        else:
            t(x + 15, b + 28, k, 21, rubric, bold, "mm")
            t(x + 58, b + 28, l, 24, brown, serif, limit=w - 64)
            line(x + 54, b + 54, x + w - 5, b + 54, faint, 1)


def hybrid():
    slip(1045, 309, 462, 336)
    t(1073, 357, "Kitchen table", 31, pine, bold)
    etching(r.icons["rice"], 1416, 326, 66, 66)
    t(1074, 396, "Rice ball   ·   1 of 4 places", 21, brown, it)
    marker(
        1052,
        423,
        450,
        [
            ("Q", "Set down blue cup"),
            ("R", "Set down coral mug"),
            ("–", "Take rice ball   ·   Hands full"),
        ],
    )
    sprig(1275, 625, 0.54, ochre)


def combined():
    slip(1045, 270, 461, 391, True)
    etching(r.icons["rice"], 1411, 316, 69, 69)
    t(1110, 341, "Kitchen table", 32, pine, bold)
    t(1110, 391, "Rice ball   ·   1 of 4 places", 22, brown, it)
    marker(
        1072,
        422,
        415,
        [
            ("Q", "Set down blue cup"),
            ("R", "Set down coral mug"),
            ("–", "Take rice ball   ·   Hands full"),
        ],
        1,
    )
    sprig(1284, 635, 0.68, ochre)


def chat():
    cover(44, 40, 404, 102)
    ribbon(67, 39, 62, 129, "XII")
    t(155, 75, "DAY  TWELVE", 17, foil, bold)
    t(153, 111, "17:42", 33, paper, serif)
    t(299, 108, "Paused", 23, foil, it)
    slip(246, 777, 774, 192)
    etching(portrait(), 266, 786, 163, 163)
    line(448, 804, 448, 942, ochre, 1)
    t(482, 829, "Aki", 40, pine, bold)
    t(481, 895, "“I could really use a drink.”", 31, brown, it)
    sprig(931, 830, 0.75, ochre)
    slip(1050, 657, 525, 339, True)
    marker(
        1077,
        705,
        471,
        [
            ("I", "How are you?"),
            ("II", "Hold hands   ·   Hands full"),
            ("III", "Borrow your mug?"),
            ("IV", "See you!"),
        ],
    )
    t(1315, 967, "Esc    Leave conversation", 19, rubric, it, "mm")


def pour():
    slip(1033, 218, 500, 508, True)
    t(1102, 296, "Pour water", 35, pine, bold)
    sprig(1446, 292, 0.75, ochre)
    t(1102, 348, "180 ml will fill Aki’s mug.", 24, brown, it)
    for i, (n, l, v) in enumerate(
        [("cup", "Blue cup", "200 to 20 ml"), ("mug", "Coral mug", "0 to 180 ml")]
    ):
        x = 1180 + i * 224
        etching(r.icons[n], x - 46, 395, 94, 94)
        t(x, 517, l, 23, brown, bold, "mm")
        t(x, 555, v, 22, rubric, it, "mm")
    line(1241, 443, 1220 + 120, 443, rubric, 2)
    t(1337, 441, "›", 34, rubric, bold, "mm")
    flag(1019, 590, 526, "E", "Pour until full", True)
    t(1286, 690, "Esc    Cancel", 21, brown, it, "mm")


def settings(keys):
    rect(0, 0, 1920, 1080, "#1617158a")
    spread(260, 137, 1400, 788)
    for x in (604, 1311):
        line(x - 237, 231, x + 237, 231, ochre, 1)
        sprig(x, 262, 0.68, ochre)
    t(604, 196, "P R O J E C T    E N G A W A", 20, rubric, bold, "mm")
    t(1311, 196, "P R E F E R E N C E S", 20, rubric, bold, "mm")
    t(604, 343, "Settings", 62, pine, serif, "mm")
    # A tinted landscape plate from the same lane as the outdoor HUD.
    scene = r.world("lane").crop((240, 96, 1650, 606)).convert("RGBA")
    etching(scene, 361, 400, 486, 176)
    rect(355, 394, 498, 188, None, 1, ochre, 2)
    t(604, 611, "Bloom Lane, at dusk", 21, brown, it, "mm")
    for i, l in enumerate(["Sound", "Controls"]):
        b = 658 + 77 * i
        if i == keys:
            flag(232, b, 601, ["I", "II"][i], l, True)
        else:
            t(393, b + 28, l, 28, pine, bold)
            t(817, b + 28, "›", 33, rubric, bold, "mm")
            line(392, b + 55, 830, b + 55, faint, 1)
    t(604, 855, "Esc    Close settings", 22, rubric, it, "mm")
    t(1311, 321, "Controls" if keys else "Sound", 43, pine, bold, "mm")
    if keys:
        for i, (l, k) in enumerate(
            zip(
                [
                    "Walk up",
                    "Walk down",
                    "Walk left",
                    "Walk right",
                    "Interact",
                    "Left hand",
                    "Right hand",
                    "Observe",
                    "Return camera",
                    "Pause time",
                    "Normal speed",
                    "Double speed",
                    "4× speed",
                    "8× speed",
                    "Close / Settings",
                ],
                [
                    "W",
                    "S",
                    "A",
                    "D",
                    "E",
                    "Q",
                    "R",
                    "O",
                    "Home",
                    "Space",
                    "1",
                    "2",
                    "3",
                    "4",
                    "Esc",
                ],
            )
        ):
            x = 1040 + i // 8 * 282
            y = 389 + i % 8 * 48
            chosen = i == 4
            if chosen:
                rect(x - 7, y - 19, 254, 41, rubric, 3)
            t(x, y, l, 21, paper if chosen else brown, bold if chosen else serif)
            t(x + 233, y, k, 20, paper if chosen else rubric, bold, "rm")
            line(x, y + 22, x + 240, y + 22, faint, 1)
        t(
            1311,
            797,
            "R already opens Right hand. Press another key.",
            22,
            rubric,
            it,
            "mm",
        )
        t(1311, 854, "Cancel      ·      Reset defaults", 23, pine, bold, "mm")
    else:
        for i, (name, value) in enumerate(
            zip(["Master", "Music", "Ambience", "Sound effects"], [80, 40, 85, 70])
        ):
            y = 399 + i * 99
            t(1048, y, name, 25, brown, bold)
            t(1564, y, f"{value}%", 24, rubric, serif, "rm")
            line(1049, y + 38, 1564, y + 38, faint, 5)
            a = 1049 + round(value * 5.15)
            line(1049, y + 38, a, y + 38, pine, 5)
            ribbon(a - 11, y + 26, 22, 37, "")
        t(1311, 799, "Changes are saved automatically.", 23, brown, it, "mm")
        t(1311, 853, "Reset defaults", 23, rubric, bold, "mm")


if __name__ == "__main__":
    ims = []
    for i, n in enumerate(
        [
            "01-torn-note",
            "02-ribbon-stack",
            "03-single-ribbon",
            "04-conversation",
            "05-pour",
            "06-sound",
            "07-controls",
        ]
    ):
        r.start(["in", "in", "in", "talk", "insink", "evening", "evening"][i])
        if i in (0, 1, 2, 4):
            hud()
        if i < 5:
            [note, ribbons, hybrid, chat, pour][i]()
        else:
            settings(i == 6)
        ims.append(r.save(n, len(r.families) - 1))
    r.start("in")
    hud()
    combined()
    ims.insert(3, r.save("08-torn-ribbon", len(r.families) - 1))
    board = I.new("RGB", (3030, 1080), pine)
    d = D.Draw(board)
    for i, title in enumerate(
        [
            "A   /   Torn note",
            "B   /   Ribbon stack",
            "C   /   Single ribbon",
            "D   /   Torn note + ribbon",
        ]
    ):
        x = 30 + 750 * i
        d.text((x, 38), title, foil, r.font(serif, 40))
        board.paste(ims[i].resize((720, 405), I.Resampling.LANCZOS), (x, 115))
        board.paste(ims[i].crop((948, 218, 1668, 738)), (x, 535))
    board.save(folder / "options.png")
