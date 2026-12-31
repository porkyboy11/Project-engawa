"""Pixel materials and lighting for timber, stone, fired clay and glazed roofs."""
from functools import lru_cache
from math import cos, exp, pi, sin
from PIL import Image, ImageColor, ImageDraw, ImageFilter


@lru_cache(None)
def rgb(c):
    return ImageColor.getrgb(c) if isinstance(c, str) else c


def mix(a, b, amount):
    return tuple(round(x+(y-x)*amount) for x, y in zip(rgb(a), rgb(b)))


@lru_cache(None)
def shades(ramp):
    anchors = [mix(ramp[0], '#151324', .54), *ramp, mix(ramp[-1], '#fff0c1', .55)]
    return [mix(a, b, i/8) for a, b in zip(anchors, anchors[1:]) for i in range(8)]


def tone(ramp, value):
    return shades(ramp)[max(0, min(47, round(value)))]


def shade_rect(p, x, y, w, h, strength=.65):
    pixels = p.image.load()
    for v in range(h):
        for u in range(w):
            a, b = p.x+x+u, p.y+y+v
            if 0 <= a < p.image.width and 0 <= b < p.image.height and pixels[a, b][3] == 255:
                pixels[a, b] = mix(pixels[a, b], '#171329', strength*(1-v/h))


def finish(p):
    # Shadow contact below the footprint, plus reflected light around paper lanterns.
    alpha = p.image.getchannel('A')
    left, top, right, bottom = alpha.getbbox()
    w = right-left
    shadow = Image.new('L', alpha.size)
    draw = ImageDraw.Draw(shadow)
    depth = min(10, max(2, w//8))
    draw.ellipse((left+2, p.y-depth, right+4, p.y+depth//2), 62)
    draw.ellipse((left+w//6, p.y-depth//2, right-w//6, p.y+3), 116)
    canvas = Image.new('RGBA', alpha.size, '#181629')
    canvas.putalpha(shadow.filter(ImageFilter.GaussianBlur(depth*.36)))
    pixels = p.image.load()
    for y in range(top, bottom):
        for x in range(left, right):
            r, g, b, a = pixels[x, y]
            if a != 255:
                continue
            # Light from the upper left. Break up broad flat areas on small props.
            delta = p.rng.uniform(-4, 4) + 5*cos((x-left)/w*pi) + 2*sin(y*.43+x*.16)
            if w < 100:
                # Bevel the light-facing edge and deepen the underside of props.
                if y > 0 and pixels[x, y-1][3] < 200:
                    delta += 17
                if y+1 < p.image.height and pixels[x, y+1][3] < 200:
                    delta -= 24
                if x+1 < p.image.width and pixels[x+1, y][3] < 200:
                    delta -= 15
            if y and pixels[x, y-1][0] < r-40:
                delta += 6
            if x and pixels[x-1, y][0] < r-40:
                delta += 4
            pixels[x, y] = tuple(max(0, min(255, round(c+delta))) for c in (r, g, b))
    canvas.alpha_composite(p.image)
    for x, y, radius in p.lights:
        for v in range(-radius, radius+1):
            for u in range(-radius, radius+1):
                a, b = p.x+x+u, p.y+y+v
                if not (0 <= a < canvas.width and 0 <= b < canvas.height):
                    continue
                amount = exp(-4*(u*u+v*v)/(radius*radius))
                r, g, blue, alpha = canvas.getpixel((a, b))
                if alpha == 255:
                    canvas.putpixel((a, b), (min(255, r+round(79*amount)),
                                             min(255, g+round(38*amount)), blue, 255))
    return canvas


def panel(p, x, y, w, h, ramp, joints=0):
    if w < 3 or h < 3:
        p.box(x, y, w, h, ramp[1])
        return
    p.box(x, y, w, h, tone(ramp, 4))
    vertical = h > w or joints
    span = joints or (w if vertical else h)
    for v in range(1, h-1):
        for u in range(1, w-1):
            cross, along = (u, v) if vertical else (v, u)
            k = cross % span
            value = 27 - 9*k/span + 2*sin(along*.26+cross*2.4)
            if joints and not k:
                value = 10
            elif k == 1:
                value += 6
            if v == 1:
                value += 6
            elif v == h-2:
                value -= 6
            if u == w-2:
                value -= 5
            p.box(x+u, y+v, 1, 1, tone(ramp, value+p.rng.uniform(-2, 2)))


def roof(p, x, y, w, h, ramp, inset, curve, thatch):
    """Hip planes meet raised corner ribs. Eaves sweep up at the tips."""
    inset = min(inset, w//3)
    half = w/2
    lift = min(h//3, curve*2)
    pitch = 6 if h >= 25 else 4
    shade_rect(p, x+3, y+h, w-4, max(6, h//3), .84)
    for u in range(w):
        d = min(u, w-1-u)
        rise = round(lift*max(0, 1-d/(half*.58))**2)
        start = round(h*max(0, 1-d/inset)**1.23)
        end = y+h-rise
        for v in range(start, h+1):
            t = v/h
            hip = inset*(1-t) + min(h*.60, w*.17)*t
            side = d < hip and w > 40
            # A course of barrel tiles, with darker returns on the east hip.
            course = (v+round(2*t*t)) % pitch
            phase = (u-half)/(1+.10*t)
            light = 26 - 6*t + 3*cos(u*.095+t) + 1.8*sin(u*.22+v*.13)
            if side:
                phase = d+v*.39
                light += 3 if u < half else -9
            if thatch:
                light += 5*sin(phase*3) + 3*sin(phase*1.55) - 5*(v%10 == 0)
            else:
                roll = int(phase+300) % 6
                light += (-6, 8, 3, -2, -1, -2)[roll]
                course = (course + (roll in (0, 1, 2))) % pitch
                light += 2.6*sin(int((phase+300)/6)*9+int(v/pitch)*4)
                light += -7 if course == pitch-1 else 4 if course == pitch-2 else 0
            if abs(d-hip) < 2 and w > 40:
                light = 36 if d < hip else 10
            if v == start:
                light = 7
            p.box(x+u, y+v-rise, 1, 1, tone(ramp, light+p.rng.uniform(-2, 2)))
        p.box(x+u, end, 1, 4, tone(ramp, 3))
        p.box(x+u, end, 1, 1, tone(ramp, 29 if u%5 else 12))
        if thatch:
            p.box(x+u, end, 1, p.rng.randint(1, 4), tone(ramp, p.rng.randint(13, 31)))
        elif u%5 == 2:
            p.oval(x+u-2, end, 5, 4, tone(ramp, 5))
            p.oval(x+u-1, end, 3, 3, tone(ramp, 22))
            p.box(x+u-1, end, 2, 1, tone(ramp, 38))
            p.box(x+u, end+1, 1, 1, tone(ramp, 10))
    panel(p, x+inset-3, y-5, w-2*inset+6, 7, ramp, 9)
    for sign in (-1, 1):
        u = x+inset if sign < 0 else x+w-inset-1
        p.oval(u-4, y-7, 8, 9, tone(ramp, 5))
        p.oval(u-3, y-6, 6, 6, tone(ramp, 28))
        p.oval(u-2, y-5, 4, 4, tone(ramp, 12))
        p.box(u-2, y-6, 3, 1, tone(ramp, 41))
        if curve:
            u = x if sign < 0 else x+w-1
            p.line([(u-4*sign, y+h-lift+2), (u+2*sign, y+h-lift-2),
                    (u+3*sign, y+h-lift-6)], tone(ramp, 5), 3)
            p.box(u+2*sign-1, y+h-lift-6, 3, 2, '#edbc6b')


def window(p, x, y, w, h, lit, lattice, trim):
    panel(p, x-2, y-2, w+4, h+5, trim)
    glass = ('#532535', '#944032', '#d57536', '#ffb955', '#ffdf8c') if lit else (
        '#1b2031', '#283742', '#406477', '#81a7a3', '#bad2b3')
    p.box(x, y, w, h, '#231b2a')
    for v in range(1, h-1):
        for u in range(1, w-1):
            light = 16+19*sin(pi*v/h)**.65 if lit else 31-16*v/h
            if not lit and (u+v*.75)%15 < 3:
                light += 5
            light -= 7*(u%6 == 1 and lattice)
            p.box(x+u, y+v, 1, 1, tone(glass, light+2*sin(u*.5)+p.rng.uniform(-1, 1)))
    for i in range(x+6, x+w-2, 6 if lattice else 10):
        p.box(i, y, 1, h, tone(trim, 8))
        if i%2 == 0:
            p.box(i+1, y+1, 1, h-2, tone(trim, 20))
    for v in range(y+h//3, y+h-2, max(4, h//3)):
        p.box(x, v, w, 1, tone(trim, 9))
    panel(p, x-3, y+h, w+6, 4, trim)
    shade_rect(p, x-1, y+h+4, w+5, 4, .5)
    if lit:
        p.lights.append((x+w//2, y+h//2, max(w, h)))


def lantern(p, x, y, ramp, w):
    p.line([(x, y-5), (x, y)], '#241929')
    for v in range(w+3):
        span = round(w*.52*max(0, 1-((v-w*.5-1)/(w*.5+2))**2)**.5)
        for u in range(-span, span+1):
            value = 36 - 17*(u/max(1, span))**2 - 5*(v%3 == 0) - 3*u/w
            p.box(x+u, y+v, 1, 1, tone(ramp, value))
    for v in (y-1, y+w+2):
        p.box(x-w//3, v, 2*(w//3)+1, 2, '#2a1926')
    p.box(x, y+w+4, 1, 3, '#d47239')
    p.lights.append((x, y+w//2, w*2))
