"""Periodic, multiscale grass fields for contiguous terrain and individual floor tiles."""
from math import floor
from random import Random
from PIL import Image

MATERIALS = {
    'Fresh grass': ('324c3a', '597a43', '94ac57', 'd4d77c'),
    'Forest duff': ('192e2d', '314c36', '566a37', 'a0a954'),
    'Autumn litter': ('352936', '654635', '996435', 'e0a042'),
    'Meadow': ('394e37', '647e3c', 'a9b956', 'e9df77'),
    'Moss garden': ('1b3432', '39583b', '74883d', 'bdc868'),
    'Clover lawn': ('244436', '437145', '78a754', 'c4dc78'),
    'Shaded verge': ('182d32', '2b4941', '47714a', '8ca966'),
    'Sunlit grass': ('46633c', '74934b', 'aec45e', 'e7e68c'),
}


def field(name, size=128, seed=109):
    rng = Random(seed)
    tones = [bytes.fromhex(c) for c in MATERIALS[name]]
    lookup = []
    for i in range(64):
        n, t = divmod(i/21, 1)
        a, b = tones[int(n)], tones[min(3, int(n)+1)]
        lookup.append(tuple(round(x+(y-x)*t) for x, y in zip(a, b)))
    image = Image.new('RGBA', (size, size))
    pixels = image.load()
    light = [[27.0 for _ in range(size)] for _ in range(size)]
    for scale, strength in [(42, 14), (18, 10), (7, 7), (3, 4)]:
        count = max(2, round(size/scale))
        grid = [[rng.uniform(-strength, strength) for _ in range(count)] for _ in range(count)]
        for y in range(size):
            v = y*count/size
            top, bottom = grid[floor(v)], grid[(floor(v)+1)%count]
            fy = v%1
            for x in range(size):
                u = x*count/size
                a, b = floor(u), (floor(u)+1)%count
                fx = u%1
                light[y][x] += ((1-fx)*top[a]+fx*top[b])*(1-fy)+((1-fx)*bottom[a]+fx*bottom[b])*fy

    def put(x, y, tone):
        pixels[x%size, y%size] = lookup[max(0, min(63, round(tone)))]

    for y in range(size):
        for x in range(size):
            put(x, y, light[y][x]+rng.uniform(-3, 3))
    for _ in range(size*size//10):
        x, y = rng.randrange(size), rng.randrange(size)
        value = light[y][x]
        for i in range(rng.randint(2, 5)):
            u, v = x+rng.randint(-2, 2), y+rng.randint(-1, 1)
            put(u, v, value-rng.randint(4, 10))
            h = rng.choice((1, 1, 2, 3))
            for j in range(h):
                put(u+(j//2)*(i%3-1), v-j-1, value+2+j*4+rng.randint(-4, 5))
    for _ in range(size*size//120):
        x, y = rng.randrange(size), rng.randrange(size)
        for _ in range(rng.randint(1, 4)):
            u, v = x+rng.randint(-4, 4), y+rng.randint(-3, 3)
            value = light[y][x]
            put(u, v+1, value-11)
            put(u, v, value+12)
            put(u+1, v, value+6)
            if name == 'Autumn litter':
                pixels[u%size, v%size] = rng.choice(((216, 114, 47), (183, 72, 35), (224, 158, 53)))
    return image
