"""Clustered crowns, ground cover and flowering understory on Engawa's pixel grid."""
from math import cos, sin, pi, sqrt
from random import Random

from PIL import Image, ImageColor, ImageDraw, ImageFilter


def colors(values):
    return [ImageColor.getrgb('#' + value) for value in values.split()]


BLUE = colors('202637 303960 424d80 55679e 6387c5 79a4de 98bef4 afdcff cceaff effeff')
PINK = colors('341e36 572942 823851 a84a67 c75976 e27289 f68e9c ffaab2 ffc6bf ffe3cf')
PLUM = colors('271f35 432441 60305d 80417a 9e5096 b767ac d584be e8a3cb f6c3df fff0dd')
GREEN = colors('172e32 1e4039 275441 386947 50834c 6c9a4d 8bb355 acc959 cddd79 eff2ae')
PINE = colors('142735 1a3540 204747 2b5a54 396d59 4a805e 669964 85b568 b3d47e d8e99a')
RED = colors('381f32 5b2634 792f33 9f3831 c34b2d dc652d eb8236 f6a53f ffcb68 ffe9a7')
AMBER = colors('392733 61372b 855125 a66b24 c78520 dfa52c eec443 f7db5e ffea8b fff6bb')
ICE = colors('1a2938 243f50 406071 648696 86a4af a4bdca c1d4d7 daeaeb eef6ef ffffe9')
LILAC = colors('241f3a 372854 503477 68499c 8662b7 a07bd2 b799e7 d6b6f2 e7d0fc fff5ed')
BARK = colors('221d2a 31242d 4a3035 633d38 855541 a06f50 bf9567 dbb986')
WHITE = colors('303342 4a5964 76868b a6ada2 c2c7b4 d1d6c4 e2e7d2 f4f8df fffff0 fffffb')


def shade(p, width, depth):
    # Soft broken penumbra, tight contact shadow at the trunk.
    shadow = Image.new('L', p.image.size)
    draw = ImageDraw.Draw(shadow)
    for i in range(70):
        a = p.rng.random()*2*pi
        radius = p.rng.random()**.5
        x = p.x + int(width*(.15+cos(a)*radius*.7))
        y = p.y + int(depth*(sin(a)*radius*.6-.25))
        r = max(2, width//4)
        draw.ellipse((x-r, y-depth//3, x+r, y+depth//3), 62+i)
    shadow = shadow.filter(ImageFilter.GaussianBlur(max(1, depth/5)))
    layer = Image.new('RGBA', p.image.size, '#161c2b')
    layer.putalpha(shadow)
    p.image.alpha_composite(layer)
    p.oval(-width//4, -3, width//2, 6, '#1218278a')


def limb(p, points, thickness, bark=BARK):
    for i, (start, end) in enumerate(zip(points, points[1:])):
        x, y = start
        u, v = end
        steps = max(abs(u-x), abs(v-y), 1)
        for j in range(steps+1):
            t = j/steps
            r = max(0, round(thickness*(1-(i+t)/(len(points)-1))*.5))
            a, b = round(x+(u-x)*t), round(y+(v-y)*t)
            p.box(a-r, b, 2*r+1, 1, bark[0])
            if r:
                p.box(a-r+1, b, 2*r-1, 1, bark[3])
                p.box(a-r+1, b, max(1, r//2), 1, bark[p.rng.choice((3, 4, 5))])
                if r > 2:
                    p.box(a, b, 1, 1, bark[p.rng.choice((1, 2, 3))])


def plume(p, x, y, w, h, palette, light=0, needles=False):
    # Each branch carries overlapping domes. Each dome shades its own smaller tufts.
    rng = p.rng
    lobes = []
    for i in range(max(10, w*2)):
        dx = rng.uniform(-.91, .91)
        dy = rng.uniform(-.9, .9)*sqrt(1-dx*dx)
        r = rng.uniform(.23, .44)
        lobes.append((dy, dx, r))
    for dy, dx, r in sorted(lobes):
        cx, cy = x+round(dx*w), y+round(dy*h)
        rx, ry = max(2, round(w*r)), max(2, round(h*r))
        base = 3.6 + light - 2.7*dy - 1.25*dx - 1.4*dx**2 + rng.uniform(-.65, .65)
        for v in range(-ry, ry+1):
            span = round(rx*sqrt(1-(v/(ry+.3))**2))
            for u in range(-span, span+1):
                a, b = u/rx, v/ry
                tone = base - 1.9*b - .9*a - .75*(a*a+b*b)
                tone += rng.uniform(-.85, .85)
                if rng.random() < .1:
                    tone += rng.choice((-1, 1.6))
                p.box(cx+u, cy+v, 1, 1, palette[max(0, min(9, round(tone)))])
        for _ in range(rx+ry):
            u = rng.randint(-rx, rx)
            v = round(ry*sqrt(1-(u/rx)**2))*rng.choice((-1, 1))
            tone = round(base - 1.7*v/ry - u/rx + rng.uniform(-1, 1))
            color = palette[max(0, min(9, tone))]
            p.line([(cx+u, cy+v), (cx+u+rng.choice((-1, 1)), cy+v+(-2 if needles else rng.choice((-1, 1))))], color)


def tree(p, form, palette, width=96, height=100):
    rng = p.rng
    shade(p, width//2, 16)
    lean = rng.choice((-1, 1))
    def point(x, y):
        return round(x*width*lean/100), -round(y*height/100)
    def branch(path, size):
        limb(p, [point(*pt) for pt in path], size)

    for dx in (-14, -8, 9, 15):
        branch([(0, 7), (dx//2, 2), (dx, rng.randint(-3, 1))], 5)
    pine = form == 'pine'
    branch([(0, 0), (-2, 13), (2, 25), (1, 36), (-7, 51), (-5, 70), (1, 89)], 10 if width > 80 else 8)
    if pine:
        tiers = [(-25, 38, 21, 8), (19, 45, 24, 9), (-4, 53, 18, 8),
                 (-24, 62, 19, 7), (17, 68, 21, 8), (-10, 77, 21, 8), (1, 88, 16, 10)]
    elif form == 'fan':
        tiers = [(-17, 48, 17, 13), (14, 47, 16, 12), (-28, 64, 15, 14),
                 (28, 65, 14, 15), (-7, 65, 18, 14), (9, 76, 18, 14), (-6, 86, 17, 11)]
    elif form == 'weeping':
        tiers = [(-32, 46, 13, 15), (32, 48, 14, 16), (-22, 65, 20, 14),
                 (20, 68, 22, 14), (-4, 83, 23, 13), (-9, 56, 18, 13), (14, 47, 15, 10)]
    else:
        tiers = [(-29, 42, 16, 10), (26, 46, 18, 12), (-8, 53, 20, 12),
                 (30, 64, 15, 11), (-26, 67, 19, 12), (10, 75, 23, 13),
                 (-7, 85, 20, 12), (-20, 57, 17, 10), (8, 61, 19, 11)]
    for x, y, w, h in tiers:
        branch([(1, max(16, y-29)), (x//3, y-15), (x*3//4, y-10), (x, y+2)], 5)
        branch([(x//3, y-15), (x-6, y-8), (x-w//2, y)], 3)
    for i, (x, y, w, h) in enumerate(tiers):
        cx, cy = point(x+rng.randint(-3, 3), y+rng.randint(-2, 2))
        rx, ry = round(w*width/100), round(h*height/100)
        light = (y-62)/21 + (.35 if i >= len(tiers)-2 else 0)
        plume(p, cx, cy, rx, ry, GREEN if form == 'wisteria' else palette, light, pine)
        if form in ('weeping', 'wisteria'):
            for _ in range(rx):
                u = cx+rng.randint(-rx, rx)
                length = rng.randint(6, max(8, height//4))
                for j in range(length):
                    if rng.random() < .12:
                        continue
                    tone = max(0, min(9, round(3+light+j/length*3+rng.uniform(-2, 1))))
                    p.box(u+round(sin(j*.3)), cy+j, 2 if j < length*.7 else 1, 1, palette[tone])
    for _ in range(42):
        x, y = rng.randint(-width//2, width//2), rng.randint(-10, 10)
        p.box(x, y-abs(x)//5, rng.choice((1, 2)), 1, palette[rng.randint(2, 7)])
    for x in (-8, 6):
        plume(p, x, -2, 5, 3, GREEN, -1)


def fern(p, kind, ramp=GREEN):
    rng = p.rng
    shade(p, 17, 7)
    for i in range(16):
        angle = i*2*pi/16
        reach = rng.randint(12, 23)
        x, y = rng.randint(-4, 4), rng.randint(-2, 2)
        for j in range(1, reach):
            t = j/reach
            u = round(cos(angle)*j)
            v = round(sin(angle)*j*.38 - reach*(1.7*t-1.22*t*t))
            tone = min(8, round(1+t*5 + rng.random()))
            spread = max(1, round(sin(t*pi)*(4 if kind == 'hosta' else 3)))
            if kind == 'hosta':
                p.oval(x+u-spread, y+v-spread, spread*2, spread*2, ramp[tone-1])
            elif j%2:
                for side in (-1, 1):
                    p.line([(x+u, y+v), (x+u+side*spread, y+v-2)], ramp[tone])
            p.box(x+u, y+v, 1, 1, ramp[tone+1])


def bloom(p, kind, ramp, height=19):
    rng = p.rng
    shade(p, 16, 7)
    if kind == 'shrub':
        for x, y, r in [(-10, -9, 12), (9, -10, 11), (0, -16, 13)]:
            plume(p, x, y, r, 8, GREEN, -.6)
        for _ in range(19):
            x = rng.randint(-17, 17)
            y = rng.randint(-25, -10)+abs(x)//3
            plume(p, x, y, 4, 3, ramp, .5)
        return
    for i in range(36):
        x = rng.randint(-15, 15)
        y = rng.randint(-4, 3)
        h = rng.randint(height//3, height)
        u = x+rng.randint(-5, 5)
        p.line([(x, y), (x, y-h//3), (u, y-h)], GREEN[rng.randint(1, 5)])
        for j in range(3):
            a = y-h*j//4
            side = rng.choice((-1, 1))
            p.poly([(x, a), (x+side*3, a-5), (x+side, a-1)], GREEN[rng.randint(2, 7)])
        if i%2:
            continue
        if kind in ('spike', 'grass'):
            for j in range(rng.randint(5, 11)):
                p.box(u+(j%2 if kind == 'spike' else j//3), y-h-j, 2, 2, ramp[min(9, j//2+rng.randint(2, 6))])
        elif kind == 'iris':
            for d in (-1, 1):
                p.line([(u, y-h), (u+d*3, y-h-2), (u+d*4, y-h)], ramp[5], 2)
            p.oval(u-1, y-h-5, 3, 5, ramp[7])
            p.box(u, y-h-1, 1, 2, AMBER[8])
        else:
            for a, b in ((-2, 0), (1, 0), (0, -2), (0, 1)):
                p.box(u+a, y-h+b, 2, 2, ramp[rng.randint(5, 9)])
            p.box(u, y-h, 1, 1, AMBER[5])


def drift(p, ramp):
    for _ in range(38):
        x = round(p.rng.gauss(0, 14))
        y = min(10, round(p.rng.gauss(-4, 6)+sin(x*.14)*3))
        p.box(x, y, 2, 1, ramp[2])
        p.box(x, y-1, p.rng.randint(1, 2), 1, ramp[p.rng.randint(5, 9)])


GROVE = (
    ('Old hill cherry', tree, 'broad', PINK, 120, 106),
    ('Weeping cherry', tree, 'weeping', PINK, 108, 105),
    ('Flowering plum', tree, 'broad', PLUM, 77, 82),
    ('Wisteria cascade', tree, 'wisteria', LILAC, 106, 102),
    ('Golden ginkgo', tree, 'fan', AMBER, 87, 115),
    ('Japanese black pine', tree, 'pine', PINE, 117, 88),
    ('Weeping willow', tree, 'weeping', GREEN, 105, 103),
    ('Mountain maple', tree, 'broad', RED, 112, 92),
    ('Camphor tree', tree, 'broad', GREEN, 106, 100),
    ('Silver cedar', tree, 'pine', ICE, 76, 123),
    ('Lady fern', fern, 'fern'), ('Blue hosta', fern, 'hosta', PINE),
    ('White azalea', bloom, 'daisy', WHITE, 16), ('Camellia', bloom, 'shrub', RED),
    ('Mountain hydrangea', bloom, 'shrub', LILAC),
    ('Shore iris', bloom, 'iris', LILAC, 21), ('White iris', bloom, 'iris', WHITE, 18),
    ('Pink cosmos', bloom, 'daisy', PINK), ('Oxeye daisies', bloom, 'daisy', WHITE, 12),
    ('Goldenrod', bloom, 'spike', AMBER, 21), ('Lupines', bloom, 'spike', LILAC, 25),
    ('Silver susuki', bloom, 'grass', WHITE, 28), ('Copper sedge', bloom, 'grass', AMBER, 13),
    ('Blossom drift', drift, PINK), ('Maple drift', drift, RED),
    ('Rain hydrangea', bloom, 'shrub', BLUE), ('Rose hydrangea', bloom, 'shrub', PINK),
    ('Snow hydrangea', bloom, 'shrub', WHITE), ('April violets', bloom, 'daisy', LILAC, 9),
    ('Creeping buttercup', bloom, 'daisy', AMBER, 8),
)
