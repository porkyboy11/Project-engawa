from atelier import *

families = ["01-Rainbell", "02-Daybook", "03-Soundings", "04-Kinfolk"]
S = "segoeui"
B = "segoeuib"
F = "constan"
M = "consolab"
J = "YuGothB.ttc"
H = "Candarab"
P = "georgia"
navy = "#202940"
edge = "#647496"
paper = "#fff2d9"
red = "#b64136"
teal = "#22555a"
deep = "#102d39"
fog = "#c2d4e3"
plum = "#482d42"
lime = "#f2cc74"


@lru_cache(None)
def font(f, s):
    return ImageFont.truetype(
        "C:/Windows/Fonts/" + f + (".ttf" if "." not in f else ""), s
    )


def t(x, y, text, s=24, c=cream, f=S, a="lm", limit=0):
    text = str(text)
    ft = font(f, s)
    if limit and ft.getlength(text) > limit:
        raise ValueError((text, ft.getlength(text), limit))
    d.text((x, y), text, c, ft, anchor=a)


def line(x, y, u, v, c=edge, w=2):
    d.line((x, y, u, v), c, w)


def rect(x, y, w, h, c, r=0, o=None, b=1):
    d.rounded_rectangle((x, y, x + w - 1, y + h - 1), r, c, o, b)


def circ(x, y, r, c, o=None, b=1):
    d.ellipse((x - r, y - r, x + r, y + r), c, o, b)


def pic(n, x, y, k=2):
    p = icons[n] if n in icons else asset(n)
    stamp(ui, p, x - p.width * k // 2, y - p.height * k // 2, k)


def flower(x, y, k=2):
    stamp(ui, flowers, x, y, k)


def face(x, y, k=2, name="aki", smile=False):
    r = 44 * k
    circ(x, y, r + 5, ink, gold, 3)
    circ(x, y, r, "#789997")
    q = portrait(name, smile)
    q.putalpha(
        I.composite(q.getchannel("A"), I.new("L", q.size), I.new("L", q.size, 255))
    )
    mask = I.new("L", q.size)
    D.Draw(mask).ellipse((0, 0, 87, 87), 255)
    q = I.composite(q, canvas(88, 88), mask)
    stamp(ui, q, x - r, y - r, k)


def panel(x, y, w, h, col=navy, border=edge):
    rect(x - 3, y + 5, w + 6, h + 3, "#11142880", 19)
    rect(x - 2, y - 2, w + 4, h + 4, ink, 17)
    rect(x, y, w, h, col, 15, border, 2)
    rect(x + 6, y + 6, w - 12, h - 12, None, 10, "#414e64", 1)
    for a in (x + 12, x + w - 13):
        for b in (y + 12, y + h - 13):
            d.polygon([(a - 3, b), (a, b - 3), (a + 3, b), (a, b + 3)], gold)


def tag(x, y, text, w=36, c=cream, bg=navy):
    rect(x, y - 16, w, 32, bg, 7, c, 2)
    t(x + w // 2, y - 1, text, 19, c, B, "mm")


def btn(x, y, w, text, on=False, dim=False):
    col = ink if on else fog if dim else cream
    rect(x, y, w, 50, mint if on else "#303c59", 8, None if on else edge)
    t(x + w // 2, y + 24, text, 22, col, B if on else S, "mm", w - 14)


def sheet(x, y, w, h):
    rect(x + 4, y + 7, w, h, "#17182975", 4)
    rect(x, y, w, h, paper, 3)
    rect(x, y, w, 9, teal)
    line(x + 17, y + 15, x + 17, y + h - 12, "#dfb7a1", 1)
    for j in range(x + 27, x + w - 5, 12):
        line(j, y + h - 9, j + 5, y + h - 9, "#ba9980", 1)


def strip(x, y, w, h):
    rect(x + 2, y + 4, w, h, "#08142165", 5)
    rect(x, y, w, h, "#102d39f5", 5)
    rect(x, y, 4, h, mint)


def kin(x, y, w, h):
    rect(x, y + 6, w, h, plum, 35)
    rect(x, y, w, h, "#fbe5bd", 35, plum, 4)
    rect(x + 9, y + 9, w - 18, h - 18, None, 26, "#c78c71", 2)


def start(scene):
    global ui, d, bg
    ui = canvas()
    d = D.Draw(ui)
    bg = world(scene)


def save(n, f=0):
    path = out / families[f]
    (path / "layers").mkdir(exist_ok=True, parents=True)
    im = bg.copy()
    im.paste(ui, mask=ui.getchannel("A"))
    im.save(path / (n + ".png"), compress_level=2)
    ui.save(path / "layers" / (n + ".png"))
    return im


def clock(tm="17:42", weather="dusk", paused=False, full=False):
    panel(44, 40, 352, 188 if full else 112)
    pic(weather, 102, 95)
    t(151, 75, "DAY  12", 19, gold, B)
    t(149, 118, tm, 45, cream, F)
    line(278, 63, 278, 129)
    t(
        332,
        77,
        {"dusk": "Dusk", "rain": "Rain", "sun": "Clear", "mist": "Mist"}[weather],
        21,
        mint,
        B,
        "mm",
    )
    t(332 if paused else 320, 113, "Paused" if paused else "2×", 21, cream, B, "mm")
    flower(4, 111, 1)
    if not paused:
        d.polygon([(343, 111), (355, 111), (349, 117)], mint)
    if full:
        line(67, 150, 371, 150)
        for i, l in enumerate(["II", "1×", "2×", "4×", "8×"]):
            tag(
                68 + i * 62,
                186,
                l,
                52,
                ink if i == 2 else cream,
                mint if i == 2 else navy,
            )


needs = ["meal", "drop", "moon", "book", "talk"]
names = ["Hunger", "Thirst", "Fatigue", "Boredom", "Loneliness"]
values = [1, 2, 1, 0, 0]


def beads(x, y, v):
    for j in range(4):
        rect(
            x - 21 + j * 11,
            y,
            9,
            6,
            ("#6a7690" if j >= v else [fog, mint, gold, pink, "#ff8668"][v]),
            2,
        )


def wellbeing(urgent=False):
    panel(1542, 40, 334, 104)
    for i, n in enumerate(needs):
        x = 1583 + i * 63
        pic(n, x, 81)
        beads(x, 118, 4 if i == 1 and urgent else values[i])
    if urgent:
        panel(1410, 163, 466, 102, "#532e43", pink)
        pic("drop", 1462, 212)
        t(1510, 194, "!!   Critical thirst", 25, pink, B)
        t(1510, 231, "Drink from your blue cup.", 23)


def hands(L="cup", R="hand", sel=0):
    for i, n in enumerate([L, R]):
        x = 44 + i * 1480
        y = 918
        on = i == sel
        panel(x, y, 352, 118, "#213c49" if on else navy, mint if on else edge)
        pic(
            "right" if i and n == "hand" else n,
            x + 57,
            y + 60,
            3 if n in ["hat", "almanac"] else 2,
        )
        tag(x + 96, y + 29, "QR"[i], 32, ink if on else cream, mint if on else navy)
        t(x + 140, y + 28, ["LEFT", "RIGHT"][i] + " HAND", 17, mint if on else fog, B)
        label, sub = {
            "cup": ("Blue cup", "200 / 250 ml"),
            "mug": ("Coral mug", "0 / 180 ml  ·  Aki’s"),
            "hand": ("Empty", "Available"),
            "hat": ("Straw hat", "Wear on head"),
            "almanac": ("Tide Almanac", "Page 133"),
            "rice": ("Rice ball", "Ready to eat"),
        }[n]
        t(x + 96, y + 63, label, 28, cream, F)
        t(x + 96, y + 91, sub, 19, fog)
        if n in ("cup", "mug"):
            rect(x + 26, y + 95, 63, 6, edge, 3)
            rect(x + 26, y + 95, 50, 6, mint, 3) if n == "cup" else None


def prompt(x, y, label, w=252, key="E"):
    panel(x, y, w, 60)
    tag(x + 17, y + 30, key, 35, mint)
    t(x + 66, y + 29, label, 22, cream, B, limit=w - 82)


def head(x, y, w, h, title, kicker, floral=True):
    panel(x, y, w, h)
    t(x + 32, y + 34, kicker, 18, mint, B)
    t(x + 31, y + 78, title, 40, cream, F)
    line(x + 30, y + 111, x + w - 30, y + 111)
    if floral:
        flower(x + w - 103, y - 22)


def row(x, y, w, label, value="", sel=False, n=None):
    if sel:
        rect(x, y, w, 58, mint, 8)
    else:
        line(x + 3, y + 57, x + w - 3, y + 57, "#46536f", 1)
    if n:
        pic(n, x + 29, y + 28, 1 if n in icons else 2)
    t(
        x + (57 if n else 14),
        y + 27,
        label,
        23,
        ink if sel else cream,
        B if sel else S,
        limit=w - 34 - (42 if n else 0) - font(S, 20).getlength(value),
    )
    t(x + w - 14, y + 28, value, 20, teal if sel else fog, S, "rm")


def a_table(block=False):
    head(1056, 302, 478, 418, "Kitchen table", "SURFACE    /    1 OF 4 PLACES")
    row(1084, 429, 422, "Rice ball", "On the table", False, "rice")
    row(1084, 502, 422, "Set down blue cup", "Left", True, "cup")
    row(1084, 569, 422, "Set down coral mug", "Right", False, "mug")
    t(1098, 672, "Take rice ball   ·   Hands full", 22, pink, B)
    line(940, 475, 1055, 475, gold, 3)
    circ(940, 475, 6, gold)
    if block:
        panel(607, 929, 706, 75, "#532e43", pink)
        t(
            960,
            965,
            "!   Both hands are full. Set something down first.",
            25,
            cream,
            B,
            "mm",
        )


def a_chat():
    clock(paused=True)
    panel(278, 743, 1364, 276)
    face(439, 873, 3, "aki")
    flower(271, 953)
    t(621, 805, "Aki", 43, gold, F)
    t(621, 868, "I could really use a drink.", 32)
    t(621, 964, "Esc    Leave conversation", 21, fog)
    line(1124, 779, 1124, 983)
    flower(1550, 711)
    for i, s in enumerate(
        [
            "How are you?",
            "Hold hands   ·   No free hand",
            "Borrow your mug?",
            "See you!",
        ]
    ):
        btn(1161, 769 + i * 58, 432, s, i == 0, i == 1)


def alt_hud(f, scene):
    chat = scene == "talk"
    obj = scene == "in"
    pause = "PAUSED" if chat else "2×"
    both = obj or chat
    if f == 1:
        sheet(1514, 36, 366, 126)
        rect(1545, 56, 78, 84, red, 4)
        t(1584, 76, "DAY", 17, paper, M, "mm")
        t(1584, 111, "12", 42, paper, M, "mm")
        t(1647, 82, "17:42", 43, ink, M)
        t(1648, 124, "DUSK  /  " + pause, 20, teal, M)
        pic("dusk", 1831, 81)
        rect(1594, 23, 97, 25, "#e6b064db")
        if chat:
            sheet(938, 219, 693, 619)
            rect(984, 203, 141, 32, "#e3af68ed")
            face(1044, 330, 1, "aki", True)
            t(1125, 316, "Aki", 46, ink, P)
            t(1126, 357, "NEIGHBOUR", 19, red, M)
            t(991, 436, "I could really use a drink.", 32, ink, "georgiai")
            line(987, 482, 1582, 482, teal)
            for i, l in enumerate(choices):
                t(996, 532 + 73 * i, "0" + str(i + 1), 23, red, M)
                t(1070, 532 + 73 * i, l, 26, ink, B if i == 0 else S)
                line(990, 567 + 73 * i, 1581, 567 + 73 * i, "#cfb592")
            return
        sheet(43, 36, 286, 81)
        for j, n in enumerate(needs):
            pic(n, 85 + 50 * j, 73, 1)
            rect(68 + 50 * j, 95, 34, 4, "#c6b999")
            rect(68 + 50 * j, 95, values[j] * 8 + 1, 4, red)
        sheet(614, 923, 692, 123)
        line(960, 937, 960, 1027, "#beaa92")
        for i, n in enumerate(["cup", "mug" if obj else "right"]):
            x = 655 + i * 344
            pic(n, x + 22, 985)
            t(x + 73, 961, ["Q  /  LEFT", "R  /  RIGHT"][i], 18, red, M)
            t(
                x + 73,
                998,
                ["Blue cup   200 ml", "Coral mug   0 ml" if obj else "Empty"][i],
                24,
                ink,
                B,
            )
        if obj:
            sheet(1364, 248, 510, 540)
            t(1406, 311, "Kitchen table", 38, ink, P)
            t(1408, 371, "01 / 04   •   ON THE SURFACE", 22, teal, M)
            pic("rice", 1446, 452)
            t(1503, 447, "Rice ball", 29, ink, B)
            t(1503, 485, "Take   /   hands full", 20, red, M)
            line(1407, 534, 1832, 534, teal)
            t(1409, 583, "SET DOWN", 20, teal, M)
            for i, n in enumerate(["Blue cup", "Coral mug"]):
                rect(1406, 613 + i * 72, 420, 60, teal if i == 0 else "#eddcbf")
                t(
                    1423,
                    642 + i * 72,
                    "QR"[i] + "    " + n,
                    25,
                    paper if i == 0 else ink,
                    M,
                )
    elif f == 2:
        strip(760, 34, 400, 59)
        pic("dusk", 799, 62, 1)
        t(832, 62, "Day 12    /    17:42    /    " + pause, 24, cream, "segoeuisl")
        if chat:
            strip(666, 383, 485, 117)
            t(698, 417, "A K I", 18, mint, B)
            t(698, 461, "I could really use a drink.", 29, cream, P)
            strip(332, 926, 1256, 85)
            for i, l in enumerate(choices):
                t(
                    376 + 306 * i,
                    966,
                    l,
                    23,
                    mint if not i else cream,
                    B if not i else S,
                )
            line(375, 993, 538, 993, mint, 3)
            return
        for i, n in enumerate(["cup", "mug" if obj else "right"]):
            x = 44 + i * 1510
            strip(x, 967, 322, 70)
            pic(n, x + 35, 1002, 1)
            t(
                x + 66,
                1001,
                [
                    "Q   Left   /   200 ml",
                    "R   Right   /   0 ml" if obj else "R   Right   /   Empty",
                ][i],
                23,
                cream,
                S,
            )
        if obj:
            strip(529, 773, 862, 119)
            t(559, 807, "Kitchen table     /     Rice ball   ·   No free hand", 22, fog)
            t(559, 856, "Q   Set down blue cup", 26, mint, B)
            t(1000, 856, "R   Set down coral mug", 26)
        else:
            strip(1586, 40, 288, 58)
            pic("drop", 1621, 68, 1)
            t(1655, 68, "Getting thirsty", 22)
    else:
        kin(44, 40, 361, 124)
        circ(105, 101, 48, plum)
        pic("dusk", 105, 101)
        t(172, 85, "17:42", 43, plum, H)
        t(172, 131, "Day 12   •   " + pause, 22, plum, H)
        if chat:
            kin(780, 238, 744, 498)
            face(779, 414, 3, "aki", True)
            t(956, 321, "Aki", 48, plum, H)
            t(956, 389, "I could really use a drink.", 32, plum, H)
            for i, l in enumerate(choices):
                x = 866 + i % 2 * 306
                y = 492 + i // 2 * 99
                rect(x, y, 289, 78, plum if not i else "#e5bf98", 36)
                t(x + 144, y + 39, l, 23, cream if not i else plum, H, "mm")
            return
        kin(53, 912, 593, 111)
        face(143, 940, 2, "you", True)
        for i, n in enumerate(needs):
            x = 281 + 79 * i
            circ(x, 968, 35, plum)
            pic(n, x, 968, 1)
            d.arc((x - 30, 938, x + 30, 998), -90, -90 + values[i] * 83, pink, 4)
        for i, n in enumerate(["cup", "mug" if obj else "right"]):
            x = 1527 + i * 206
            circ(x, 902, 79, plum, lime, 5)
            pic(n, x, 893, 3)
            tag(x - 39, 962, ["Q   L", "R   R"][i], 78, plum, lime)
            rect(x - 93, 993, 186, 46, plum, 22)
            t(
                x,
                1015,
                ["Blue cup  200 ml", "Mug  0 ml" if obj else "Empty"][i],
                21,
                cream,
                H,
                "mm",
            )
        if obj:
            circ(1312, 474, 162, plum, lime, 5)
            pic("rice", 1312, 429)
            t(1312, 489, "Kitchen table", 31, cream, H, "mm")
            t(1312, 532, "1 of 4 places", 22, lime, H, "mm")
            for x, y, l in [
                (1312, 294, "Take  •  hands full"),
                (1154, 625, "Q   Place cup"),
                (1470, 625, "R   Place mug"),
            ]:
                kin(x - 151, y - 38, 302, 76)
                t(x, y, l, 25, plum, H, "mm")


choices = ["How are you?", "Hold hands  ·  full", "Borrow your mug?", "See you!"]


def first():
    for f in range(4):
        for j, scene in enumerate(["lane", "in", "talk"]):
            start(scene)
            if f:
                alt_hud(f, scene)
            elif j == 2:
                a_chat()
            else:
                clock()
                wellbeing()
                hands(R="mug" if j else "hand")
                if j:
                    a_table()
            save(["01-walk", "02-table", "03-conversation"][j], f)


def group(x, y, w, rows):
    for i, v in enumerate(rows):
        row(x, y + 62 * i, w, *v)


def life():
    start("intable")
    clock("10:18", "sun")
    wellbeing()
    hands("hand")
    prompt(945, 455, "Kitchen table")
    save("04-indoor")
    start("evening")
    clock("18:54", full=True)
    hands("almanac")
    wellbeing()
    save("05-evening")
    start("rain")
    clock("16:23", "rain")
    wellbeing()
    hands("hand")
    save("06-shower")
    start("garden")
    clock("13:25", "sun")
    wellbeing(True)
    hands()
    save("07-thirst")
    start("tide")
    strip(732, 963, 456, 64)
    t(960, 996, "Watching the tide     /     E   Stand up", 23, cream, S, "mm")
    save("08-tide")
    start("intable")
    clock("10:18", "sun")
    hands("hand")
    head(1024, 203, 498, 546, "Kitchen table", "SURFACE    /    3 OF 4 PLACES")
    group(
        1054,
        334,
        438,
        [
            ("Blue cup", "250 / 250 ml", True, "cup"),
            ("Coral mug", "0 / 180 ml", False, "mug"),
            ("Rice ball", "", False, "rice"),
            ("Free place", "1 remaining"),
        ],
    )
    t(1056, 621, "Take blue cup with…", 25, cream, F)
    btn(1056, 657, 207, "Q   Left hand", True)
    btn(1277, 657, 207, "R   Right hand")
    save("09-take")
    start("insink")
    clock("10:26", "sun")
    hands()
    head(1040, 215, 490, 451, "Kitchen sink", "TAP    /    IN REACH")
    group(
        1068,
        344,
        434,
        [
            ("Fill blue cup", "+50 ml", True, "cup"),
            ("Empty blue cup", "200 ml", False, "drop"),
            ("Open cupboard", "Closed"),
        ],
    )
    t(1080, 565, "Right hand free for the tap.", 23, mint)
    t(1080, 607, "Open the cupboard to store items.", 21, fog)
    save("10-tap")
    start("insink")
    clock("10:29", "sun")
    hands(R="mug")
    head(994, 248, 600, 496, "Pour water", "PREVIEW    /    BETWEEN HANDS")
    for i, (n, label, amt, pre, post) in enumerate(
        [
            ("cup", "Blue cup", "200 to 20 ml", 0.8, 0.08),
            ("mug", "Aki’s coral mug", "0 to 180 ml", 0, 1),
        ]
    ):
        x = 1140 + 302 * i
        pic(n, x, 440, 4)
        t(x, 532, label, 26, cream, F, "mm")
        rect(x - 99, 565, 198, 12, edge, 6)
        rect(x - 99, 565, int(198 * post), 12, mint, 6)
        line(x - 99 + int(198 * pre), 560, x - 99 + int(198 * pre), 581, gold, 3)
        t(x, 610, amt, 22, fog, S, "mm")
    line(1230, 447, 1356, 447, mint, 4)
    d.polygon([(1356, 438), (1370, 447), (1356, 456)], mint)
    t(1294, 421, "180 ml", 21, gold, B, "mm")
    btn(1029, 660, 161, "Cancel")
    btn(1208, 660, 349, "Pour until full", True)
    save("11-pour")
    start("in")
    clock()
    hands(R="mug")
    a_table(True)
    save("12-full-hands")
    start("instore")
    clock("10:39", "sun")
    hands()
    head(1080, 146, 588, 669, "Cupboard", "OPEN    /    6 OF 12 PLACES")
    group(
        1110,
        275,
        528,
        [
            ("Straw hat", "Yours", True, "hat"),
            ("Rice ball", "Shelf 1   ·   02", False, "rice"),
            ("Rice ball", "Shelf 1   ·   03", False, "rice"),
            ("Tide Almanac", "Shelf 1   ·   04", False, "almanac"),
            ("Blue cup", "Shelf 2   ·   01", False, "cup"),
            ("Rice ball", "Shelf 2   ·   02", False, "rice"),
        ],
    )
    btn(1110, 666, 255, "R   Take hat", True)
    btn(1383, 666, 255, "Q   Store cup")
    t(1374, 766, "Close cupboard", 22, fog, S, "mm")
    save("13-storage")
    start("garden")
    hands("hat")
    head(880, 177, 780, 587, "What I’m wearing", "PERSONAL    /    CLOTHING")
    face(1035, 436, 2, "you", True)
    pic("hat", 1032, 345, 9)
    t(1036, 591, "Try on", 22, gold, B, "mm")
    group(
        1170,
        324,
        454,
        [
            ("Head", "Empty", True),
            ("Torso", "Cotton shirt"),
            ("Outerwear", "Empty"),
            ("Feet", "Canvas shoes"),
        ],
    )
    t(1175, 612, "Select a garment to remove it.", 21, fog)
    btn(919, 670, 700, "Wear straw hat from left hand", True)
    save("14-clothes")
    start("hear")
    clock()
    for x, y, w, l, tx, ty in [
        (483, 361, 357, "Found any shells, Mio?", 577, 483),
        (181, 440, 234, "A pink one!", 432, 537),
    ]:
        d.polygon([(tx - 24, y + 63), (tx - 6, y + 63), (tx, ty)], cream)
        rect(x, y, w, 78, cream, 25)
        t(x + w // 2, y + 38, l, 25, ink, B, "mm")
    save("15-overheard")
    start("talk")
    head(1020, 114, 722, 832, "Aki", "MY NOTES    /    NEIGHBOURS")
    face(1162, 358, 2, "aki", True)
    t(1305, 308, "Next door", 32, cream, F)
    t(1305, 364, "Lives with Mio", 24)
    t(1305, 409, "Mio’s parent and caregiver", 22, fog)
    line(1054, 493, 1706, 493)
    t(1056, 546, "LAST CONVERSATION     /     DAY 12", 18, mint, B)
    t(1055, 604, "“I could really use a drink.”", 32, cream, "constani")
    pic("mug", 1095, 738, 3)
    t(1172, 708, "Borrowed from Aki", 24, gold, B)
    t(1172, 754, "Return his coral mug to his table.", 23)
    btn(1055, 853, 651, "View household")
    save("16-notes")
    start("tide")
    panel(600, 918, 720, 106)
    pic("book", 664, 969)
    t(728, 954, "Tide Almanac", 29, cream, F)
    t(728, 994, "Page 133", 21, mint, B)
    btn(1055, 947, 225, "Close book")
    save("17-reading")


def watch():
    for mode in range(3):
        start("observe")
        clock("18:05")
        strip(660, 40, 600, 75)
        t(
            960,
            77,
            "O    OBSERVING     /     Aki     /     Release follow",
            23,
            mint,
            B,
            "mm",
        )
        strip(454, 977, 1012, 62)
        t(
            960,
            1007,
            "WASD   Pan      •      Middle drag      •      Wheel   Zoom      •      Home   Return      •      O   Exit",
            21,
            cream,
            S,
            "mm",
        )
        circ(960, 861, 9, mint, ink, 3)
        if mode == 0:
            strip(42, 210, 355, 636)
            t(69, 250, "Residents   /   11", 31, cream, F)
            rect(67, 293, 301, 48, "#203f4c", 6)
            t(86, 316, "Find by name…", 21, fog)
            group(
                68,
                362,
                296,
                [
                    ("Aki", "Following", True),
                    ("Mio",),
                    ("Hana",),
                    ("Sachi",),
                    ("Yui",),
                    ("Kito",),
                ],
            )
            t(80, 782, "1–6    /    Next  ›", 22, mint, B)
            strip(1322, 721, 550, 192)
            face(1401, 806, 1)
            t(1475, 766, "Aki", 32, cream, F)
            t(1475, 815, "Looking for a drink", 25)
            t(1475, 869, "Inspect   ›", 21, mint, B)
        elif mode == 1:
            strip(1224, 119, 650, 819)
            t(1260, 168, "AKI     /     SIMULATION", 19, mint, B)
            t(1260, 234, "Find something to drink", 35, cream, F)
            t(
                1260,
                304,
                "“I’m thirsty. My mug should be there.”",
                25,
                cream,
                "constani",
            )
            group(
                1258,
                357,
                582,
                [
                    ("Plan", "Check the kitchen table"),
                    ("If it’s gone", "Look in the cupboard"),
                    ("Hands", "Both free"),
                ],
            )
            for i, n in enumerate(needs):
                x = 1309 + i * 119
                pic(n, x, 617)
                t(x, 673, names[i], 18, fog, S, "mm")
                t(x, 708, [24, 78, 10, 17, 8][i], 24, cream, B, "mm")
            row(1258, 769, 582, "Knowledge", "1 mismatch", True)
            row(1258, 836, 582, "Daily activity", "Meals, drinks & setbacks")
        else:
            strip(1118, 210, 758, 607)
            pic("mug", 1215, 314, 4)
            t(1310, 279, "AKI    /    OBJECT MEMORY", 19, mint, B)
            t(1309, 338, "Coral mug", 44, cream, F)
            line(1154, 408, 1838, 408)
            line(1186, 469, 1186, 632, fog, 3)
            for i, (l, v) in enumerate(
                [
                    ("AKI EXPECTS", "Home kitchen table"),
                    ("ACTUAL LOCATION", "Your right hand"),
                ]
            ):
                y = 470 + 148 * i
                circ(1186, y, 12, deep if not i else gold, gold, 3)
                t(1231, y, l, 19, gold, B)
                t(1231, y + 50, v, 30)
            t(1160, 752, "Aki hasn’t checked the table yet.", 24, mint)
        save(["18-follow", "19-intentions", "20-belief"][mode])
    start("hear")
    head(908, 155, 826, 739, "The cottage next door", "MY NOTES    /    HOUSEHOLDS")
    t(952, 321, "SHARED HOME", 19, mint, B)
    for i, n in enumerate(["aki", "mio"]):
        x = 1106 + i * 430
        face(x, 469, 2, n, True)
        t(x, 608, ["Aki   ·   Adult", "Mio   ·   Child"][i], 28, cream, F, "mm")
    line(952, 658, 1694, 658)
    t(952, 700, "KNOWN CONNECTIONS", 19, mint, B)
    row(948, 731, 748, "Aki is Mio’s parent", "Family")
    row(948, 796, 748, "Aki cares for Mio", "Care")
    save("21-household")


def system():
    for mode in range(4):
        start("evening")
        rect(0, 0, 1920, 1080, "#10132862")
        x = 206
        y = 169
        head(x, y, 440, 728, "Paused", "DAY 12     /     18:54")
        for i, n in enumerate(
            ["Resume", "Save", "Load", "Sound", "Controls", "Return to title", "Quit"]
        ):
            row(237, 314 + 74 * i, 378, n, "", [0, 2, 3, 4][mode] == i)
        if mode == 1:
            head(694, 169, 884, 728, "Load game", "THIS DEVICE    /    ONE LOCAL SAVE")
            thumb = world("garden").resize((400, 225))
            stamp(ui, thumb, 731, 324)
            t(1172, 365, "Day 12", 38, gold, F)
            t(1172, 422, "13:25   /   Garden", 26)
            t(1172, 477, "Last saved today, 14:06", 21, fog)
            row(730, 607, 811, "Backup available", "For recovery")
            t(740, 716, "Loading replaces your unsaved progress.", 24, gold)
            btn(736, 795, 232, "Cancel")
            btn(992, 795, 544, "Load this moment", True)
        if mode == 2:
            head(694, 169, 884, 728, "Sound", "SETTINGS    /    SAVED AUTOMATICALLY")
            for i, l in enumerate(["Master", "Music", "Ambience", "Sound effects"]):
                y = 368 + 101 * i
                v = [80, 40, 85, 70][i]
                t(749, y, l, 25)
                rect(989, y - 5, 415, 10, edge, 5)
                rect(989, y - 5, v * 4, 10, mint, 5)
                circ(989 + v * 4, y, 13, cream, ink, 2)
                t(1514, y, str(v) + "%", 24, gold, B, "rm")
            btn(745, 785, 331, "Reset defaults")
            btn(1103, 785, 421, "Done", True)
        if mode == 3:
            head(
                694,
                116,
                1070,
                848,
                "Controls",
                "LOCAL BINDINGS    /    SELECT AN ACTION",
            )
            for i, (n, k) in enumerate(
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
                row(732 + i // 8 * 507, 251 + i % 8 * 61, 478, n, k, i == 4)
            t(
                746,
                792,
                "R is already bound to Right hand. Press another key.",
                24,
                gold,
                B,
            )
            btn(739, 866, 310, "Reset defaults")
            btn(1073, 866, 310, "Cancel")
            btn(1406, 866, 310, "Confirm", False, True)
        save(["22-pause", "23-load", "24-sound", "25-controls"][mode])
    start("title")
    rect(0, 0, 1920, 1080, "#11162a59")
    panel(549, 136, 822, 785)
    flower(809, 67, 5)
    t(960, 362, "P R O J E C T", 25, mint, B, "mm")
    t(960, 467, "Engawa", 119, cream, F, "mm")
    line(706, 565, 1214, 565, gold)
    btn(728, 612, 464, "Continue   ·   Day 12", True)
    for i, s in enumerate(["New game", "Load game", "Settings", "Quit"]):
        t(960, 706 + i * 54, s, 25, cream, S, "mm")
    save("26-title")


def furnish():
    for i in range(4):
        start("inbuild")
        panel(45, 38, 539, 76)
        t(74, 74, "Furnish    /    Cottage", 30, cream, F)
        t(548, 76, "Done", 24, mint, B, "rm")
        panel(1255, 38, 619, 76)
        t(
            1565,
            75,
            "Move      Remove      Undo      Redo      Grid: on",
            23,
            cream,
            B,
            "mm",
        )
        if not i:
            panel(46, 685, 1828, 353)
            t(84, 735, "Catalogue", 33, cream, F)
            t(
                366,
                737,
                "All      Seating      Tables      Beds      Storage      Kitchen      Plants      Outdoors",
                22,
                mint,
                B,
            )
            rect(1326, 707, 331, 56, ink, 9)
            t(1349, 735, "Search furniture…", 22, fog)
            btn(1674, 708, 162, "Filters")
            for j, n in enumerate(
                [
                    "chair",
                    "bench",
                    "table",
                    "sink",
                    "cupboard",
                    "bed",
                    "pot",
                    "wardrobe",
                ]
            ):
                x = 83 + 222 * j
                rect(
                    x,
                    790,
                    200,
                    213,
                    "#3c5760" if not j else "#35415a",
                    13,
                    mint if not j else edge,
                    3 if not j else 1,
                )
                pic(n, x + 100, 875, 3 if n in ["bed", "wardrobe"] else 4)
                t(
                    x + 100,
                    968,
                    [
                        "Chair",
                        "Bench",
                        "Table",
                        "Sink",
                        "Cupboard",
                        "Bed",
                        "Plant",
                        "Wardrobe",
                    ][j],
                    22,
                    cream,
                    B,
                    "mm",
                )
        else:
            for j in range(11):
                line(240 + 144 * j, 109, 240 + 144 * j, 972, "#fff4c76b", 2)
            for j in range(7):
                line(240, 108 + 144 * j, 1680, 108 + 144 * j, "#fff4c76b", 2)
            x, y = [(960, 684), (960, 396), (816, 396)][i - 1]
            c = [mint, gold, pink][i - 1]
            rect(x, y, 144, 144, c + "55", 4, c, 5)
            pic("directional/chair_1" if i == 2 else "chair", x + 72, y + 35, 9)
            rect(x, y, 144, 144, None, 4, c, 5)
            if i == 3:
                line(x, y, x + 144, y + 144, c, 8)
                line(x + 144, y, x, y + 144, c, 8)
            elif i == 2:
                for a in range(0, 143, 18):
                    line(x + a, y, x + a + 8, y + 14, gold, 5)
            dx, dy = [(0, 1), (-1, 0), (0, 1)][i - 1]
            X = x + 72 + dx * 98
            Y = y + 72 + dy * 98
            d.polygon(
                [
                    (X + dx * 20, Y + dy * 20),
                    (X + dy * 18, Y + dx * 18),
                    (X - dy * 18, Y - dx * 18),
                ],
                c,
            )
            head(
                1281,
                245,
                565,
                532,
                "Cedar chair",
                "SEATING    /    1 × 1    /    ONE PERSON",
            )
            row(1313, 385, 501, "Facing", "West" if i == 2 else "South")
            row(1313, 450, 501, "Finish", "Natural cedar")
            t(
                1329,
                579,
                [
                    "Ready to place",
                    "!   Seat faces the table",
                    "×   Overlaps the table",
                ][i - 1],
                26,
                c,
                B,
            )
            btn(1314, 671, 177, "Rotate")
            btn(
                1505,
                671,
                309,
                ["Place", "Place anyway", "Blocked"][i - 1],
                i != 3,
                i == 3,
            )
        save(["27-catalogue", "28-place", "29-warning", "30-collision"][i])


def later():
    start("market")
    clock("11:05", "sun")
    hands("hand", "rice", 1)
    sheet(1196, 133, 582, 745)
    t(1494, 202, "ISLAND MARKET", 34, teal, M, "mm")
    t(1494, 255, "REGISTER  01    /    DAY 12", 21, red, M, "mm")
    line(1242, 303, 1739, 303, teal)
    pic("rice", 1292, 394, 3)
    t(1364, 375, "Rice ball", 29, ink, B)
    t(1364, 415, "In right hand", 22, teal)
    t(1727, 387, "¥140", 29, ink, M, "rm")
    line(1242, 486, 1739, 486, teal)
    t(1249, 548, "TOTAL", 25, teal, M)
    t(1728, 548, "¥140", 37, ink, M, "rm")
    t(1247, 615, "Cash after payment", 24, ink)
    t(1728, 615, "¥2,860", 24, ink, M, "rm")
    rect(1248, 694, 480, 65, teal, 5)
    t(1488, 726, "Pay ¥140", 26, paper, B, "mm")
    t(1488, 809, "Return to counter", 23, red, B, "mm")
    save("31-checkout")
    start("bar")
    head(1195, 100, 643, 867, "At the counter", "EVENING MENU    /    SEAT 3")
    group(
        1232,
        254,
        568,
        [
            ("Grilled rice ball", "¥250", True, "rice"),
            ("Edamame", "¥320"),
            ("Chicken skewers", "¥460"),
            ("Cold barley tea", "¥180"),
        ],
    )
    t(1251, 575, "YOUR ORDER", 20, mint, B)
    row(1232, 612, 568, "Grilled rice ball   × 1", "¥250")
    t(1250, 738, "Served here at the counter.", 24, fog)
    btn(1235, 847, 565, "Order   ·   ¥250", True)
    save("32-supper")
    start("garden")
    sheet(785, 112, 944, 847)
    line(1220, 136, 1220, 925, "#c9b291", 3)
    t(844, 214, "Thursday", 46, ink, P)
    t(847, 279, "JUNE   /   12", 26, red, M)
    t(1263, 215, "Household cash", 35, ink, P)
    t(1263, 280, "THIS WEEK", 21, teal, M)
    for i, (l, v) in enumerate(
        [
            ("09:00", "Market shift"),
            ("13:00", "Finish work"),
            ("17:30", "Return Aki’s mug"),
        ]
    ):
        y = 396 + i * 107
        t(843, y, l, 24, red, M)
        t(944, y, v, 24, ink)
        line(842, y + 47, 1177, y + 47, "#c6ad91")
    for i, (l, v) in enumerate(
        [
            ("Opening cash", "¥3,000"),
            ("Market", "−¥140"),
            ("Supper", "−¥250"),
            ("Remaining", "¥2,610"),
        ]
    ):
        y = 396 + i * 107
        t(1263, y, l, 24, ink)
        t(1672, y, v, 25, teal, M, "rm")
        line(1263, y + 47, 1672, y + 47, "#c6ad91")
    flower(824, 730, 4)
    t(1263, 868, "Receipts   ›", 24, red, B)
    save("33-diary")
    start("lane")
    clock()
    hands(R="hand")
    panel(598, 932, 724, 87)
    pic("drop", 659, 973)
    t(722, 974, "You drank 50 ml.", 26, cream, B)
    t(1268, 974, "200 ml left", 21, mint, S, "rm")
    save("34-drink")
    start("talk")
    clock()
    hands("hand", "hand", 0)
    panel(1524, 918, 352, 118)
    face(1583, 977, 1)
    tag(1642, 950, "R")
    t(1692, 950, "RIGHT HAND", 17, mint, B)
    t(1642, 988, "Holding Aki’s hand", 22, cream, B)
    t(1642, 1015, "Let go", 19, mint)
    save("35-together")


def studies():
    global ui, d
    folder = out / "studies"
    folder.mkdir(exist_ok=True)
    atlas = canvas(224, 64)
    for i, p in enumerate(icons.values()):
        stamp(atlas, p, i % 7 * 32, i // 7 * 32)
    atlas.save(folder / "icons-32.png")
    flowers.save(folder / "rainbell.png")
    portraits = canvas(528, 88)
    for i in range(6):
        stamp(portraits, portrait(["aki", "mio", "you"][i // 2], i % 2), 88 * i, 0)
    portraits.save(folder / "expressions-88.png")

    def board(l, k):
        global ui, d
        ui = I.new("RGBA", (1920, 1080), "#141929")
        d = D.Draw(ui)
        t(
            78,
            70,
            "ENGAWA    /    RAINBELL                                      " + k,
            21,
            mint,
            B,
        )
        t(75, 144, l, 56, cream, F)
        flower(1658, 25, 3)
        line(79, 207, 1839, 207)

    board("A small vocabulary", "01    •    PIXEL STUDIES")
    for i, (n, p) in enumerate(icons.items()):
        x = 198 + i % 7 * 251
        y = 334 + i // 7 * 222
        pic(n, x, y, 5)
        t(x, y + 101, n.upper(), 19, fog, B, "mm")
    for i in range(6):
        face(295 + i * 266, 874, 2, ["aki", "mio", "you"][i // 2], i % 2)
    ui.save(folder / "01-illustration.png")
    board("Reading the hands", "02    •    COMPONENT STATES")
    for i, l in enumerate(
        ["Default", "Hover", "Pressed", "Selected", "Keyboard focus", "Unavailable"]
    ):
        x = 80 + i % 3 * 597
        y = 275 + i // 3 * 154
        t(x, y, l, 22, fog, B)
        rect(
            x,
            y + 41 + (3 if i == 2 else 0),
            526,
            70,
            [navy, "#3c526a", "#89adab", mint, navy, navy][i],
            9,
            gold if i == 4 else edge,
            4 if i == 4 else 1,
        )
        pic("cup", x + 48, y + 75, 1)
        t(
            x + 90,
            y + 74,
            "Fill blue cup" if i < 5 else "Fill   /   Free the other hand first",
            24,
            ink if i in (2, 3) else (fog if i == 5 else cream),
            B,
        )
        if i == 3:
            t(x + 486, y + 73, "Q", 24, ink, B, "rm")
    for i, l in enumerate(
        ["Comfortable", "Increasing", "Significant", "!   Urgent", "!!   Critical"]
    ):
        x = 235 + i * 358
        pic("drop", x, 694, 3)
        beads(x, 754, i)
        t(x, 806, l, 24, pink if i >= 3 else cream, B, "mm")
    hands(R="mug")
    t(960, 981, "Two occupied hands    /    Left selected", 28, cream, F, "mm")
    ui.save(folder / "02-states.png")
    board("What reaches the player", "03    •    FEEDBACK")
    for i, (a, b, n) in enumerate(
        [
            ("You drank 50 ml.", "200 ml left", "drop"),
            ("Aki agreed to lend you his mug.", "In notes", "mug"),
            ("Mio needs to go home.", "Hand free", "right"),
            ("Saved this moment.", "Day 3, 18:42", "dusk"),
            ("You feel lonely.", "!   Urgent", "talk"),
        ]
    ):
        y = 263 + i * 150
        panel(82, y, 839, 112)
        pic(n, 150, y + 55)
        t(219, y + 54, a, 25, cream, B)
        t(873, y + 54, b, 22, mint if i != 4 else pink, S, "rm")
    for i, (l, m) in enumerate(
        [
            ("Spoken", "Found any shells, Mio?"),
            ("Thought", "Where did I leave it?"),
            ("Asleep", "Z z z"),
            ("Reaction", "!   It’s gone."),
            ("Environment", "The rain’s letting up."),
        ]
    ):
        y = 315 + i * 150
        t(1050, y, l, 22, fog, B)
        rect(
            1294,
            y - 37,
            511,
            74,
            [cream, "#d1cfef", navy, gold, deep][i],
            28 if i != 4 else 6,
        )
        t(1549, y, m, 25, cream if i in (2, 4) else ink, B, "mm")
        if i == 1:
            circ(1341, y + 43, 9, "#d1cfef")
            circ(1325, y + 58, 5, "#d1cfef")
        if i == 0:
            d.polygon([(1340, y + 34), (1370, y + 34), (1335, y + 54)], cream)
    ui.save(folder / "03-feedback.png")
    board("A conversation at Stillwater", "04    •    DETAIL    /    2×")
    crop = load(out / families[0] / "03-conversation.png").crop((255, 710, 1130, 1040))
    stamp(ui, crop, 85, 286, 2)
    ui.save(folder / "04-closeup.png")
    for i, label in enumerate(["Walking", "Kitchen table", "Conversation"]):
        ui = I.new("RGB", (2600, 1650), "#141929")
        d = D.Draw(ui)
        t(54, 74, "Engawa    /    " + label, 49, cream, F)
        t(2544, 76, "DIRECTION STUDY     •     0" + str(i + 1), 24, mint, B, "rm")
        for j, f in enumerate(families):
            x = 48 + j % 2 * 1276
            y = 183 + j // 2 * 742
            t(x, y - 25, f.replace("-", "   /   "), 27, gold, B)
            ui.paste(
                I.open(sorted((out / f).glob("*.png"))[i]).resize(
                    (1224, 689), I.Resampling.LANCZOS
                ),
                (x, y),
            )
        ui.save(out / ("compare-" + str(i + 1) + ".png"))


if __name__ == "__main__":
    first()
    life()
    watch()
    system()
    furnish()
    later()
    studies()
