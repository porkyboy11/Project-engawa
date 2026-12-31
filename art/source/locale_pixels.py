"""Native-resolution drawing tools shared by the Engawa locale sprites."""

from math import sqrt
from random import Random

import joinery

from PIL import Image, ImageDraw


INK = '#332d39'
WOOD = ('#4b3338', '#714744', '#a46c50', '#d69a63', '#efc28a')
STONE = ('#3d414e', '#595d69', '#82848c', '#a7a5a1', '#cecab7')
RED = ('#492936', '#77343c', '#ae493e', '#de694b', '#f39b62')
BLUE = ('#263447', '#384d65', '#57748a', '#7c9eaa', '#acd0c4')
MOSS = ('#263d3c', '#395745', '#567955', '#7f9f60', '#abc47a')
TILE = ('#30333d', '#444552', '#606173', '#82838f', '#a4a4a1')
TEAL = ('#233840', '#35565b', '#4c7b79', '#71a39a', '#aed2b4')
GOLD = ('#634341', '#956043', '#c99651', '#eac470', '#fff0aa')
PLASTER = ('#675053', '#9c7664', '#cab095', '#e6d1ab', '#f4e3bc')
SAKURA = ('#58384e', '#90546c', '#c3758b', '#e9a4ac', '#ffccd0')
MAPLE = ('#593239', '#8c3d41', '#bd553f', '#e07d44', '#f4aa5b')
SNOW = ('#495a73', '#7889a4', '#a4bad0', '#cfe0e4', '#f3f2e1')
REED = ('#3c4940', '#5e673e', '#86924c', '#b3b65d', '#dfcb76')
PURPLE = ('#42384d', '#62516f', '#856988', '#b089ad', '#d7acce')


class Pixels:
    def __init__(self, size=(192, 176), pivot=(96, 160), seed=0):
        self.image = Image.new('RGBA', size)
        self.draw = ImageDraw.Draw(self.image)
        self.x, self.y = pivot
        self.rng = Random(seed)
        self.lights = []

    def box(self, x, y, w, h, color):
        if w > 0 and h > 0:
            self.draw.rectangle((self.x+x, self.y+y, self.x+x+w-1, self.y+y+h-1), fill=color)

    def oval(self, x, y, w, h, color):
        self.draw.ellipse((self.x+x, self.y+y, self.x+x+w-1, self.y+y+h-1), fill=color)

    def poly(self, xy, color):
        self.draw.polygon([(self.x+x, self.y+y) for x, y in xy], fill=color)

    def line(self, xy, color, width=1):
        self.draw.line([(self.x+x, self.y+y) for x, y in xy], fill=color, width=width)

    def shadow(self, x, y, w, h):
        self.oval(x, y, w, h, '#2623371c')
        self.oval(x+2, y+1, w-4, h-2, '#29273331')
        self.oval(x+w//6, y+2, w*2//3, h-3, '#30283347')

    def panel(self, x, y, w, h, ramp, joints=0):
        joinery.panel(self, x, y, w, h, ramp, joints)

    def plank(self, x, y, w, h, ramp=WOOD):
        self.panel(x, y, w, h, ramp)
        if h < 4 or w < 3:
            return
        for _ in range(w*h//80):
            u = self.rng.randrange(x+1, x+w-1)
            v = self.rng.randrange(y+2, y+h-1)
            self.box(u, v, min(x+w-1-u, self.rng.randrange(2, 5)), 1, self.rng.choice(ramp[1:4]))

    def block(self, x, y, w, h, depth, top=WOOD, front=None):
        front = front or top
        self.poly([(x, y), (x+depth, y-depth), (x+w+depth-1, y-depth),
                   (x+w+depth-1, y+h-depth-1), (x+w-1, y+h-1), (x, y+h-1)], INK)
        self.poly([(x+1, y), (x+depth, y-depth+1), (x+w+depth-2, y-depth+1),
                   (x+w-1, y)], top[3])
        self.line([(x+1, y), (x+depth, y-depth+1), (x+w+depth-2, y-depth+1)], top[4])
        self.poly([(x+w-1, y+1), (x+w+depth-2, y-depth+1),
                   (x+w+depth-2, y+h-depth-2), (x+w-1, y+h-2)], front[1])
        self.panel(x, y, w, h, front)

    def window(self, x, y, w, h, lit=False, lattice=False, trim=WOOD):
        joinery.window(self, x, y, w, h, lit, lattice, trim)

    def roof(self, x, y, w, h, ramp=TILE, inset=12, curve=0, thatch=False):
        joinery.roof(self, x, y, w, h, ramp, inset, curve, thatch)

    def lantern(self, x, y, ramp=RED, w=8):
        joinery.lantern(self, x, y, ramp, w)

    def foliage(self, x, y, rx, ry, ramp=MOSS, density=1):
        # Irregular silhouettes and stacked light clusters, lit from the upper left.
        self.oval(x-rx, y-ry, 2*rx+1, 2*ry+1, ramp[0])
        for _ in range(max(8, rx*ry//4)*density):
            u = self.rng.randint(-rx, rx)
            v = self.rng.randint(-ry, ry)
            if (u/rx)**2 + (v/ry)**2 > 1.03:
                continue
            light = -0.53*u/rx - 0.83*v/ry + self.rng.uniform(-.55, .6)
            tone = max(1, min(4, int(2.25+1.4*light)))
            w = self.rng.randint(2, 5 if rx > 9 else 3)
            h = self.rng.randint(2, 4)
            self.oval(x+u-w//2, y+v-h//2, w, h, ramp[tone])
            if tone == 4 and ramp == SAKURA:
                self.box(x+u, y+v, 1, 1, '#fff2da')

    def rock(self, x, y, w, h, ramp=STONE):
        self.shadow(x-2, y-3, w+6, 7)
        shape = [(x, y-3), (x+w//7, y-h//2), (x+w//3, y-h), (x+w*3//4, y-h+2),
                 (x+w-1, y-h//3), (x+w-2, y), (x+w//5, y+1)]
        self.poly(shape, ramp[0])
        self.poly([shape[1], shape[2], shape[3], (x+w*3//4, y-h//2), (x+w//3, y-h//3)], ramp[3])
        self.poly([shape[1], (x+w//3, y-h//3), (x+w*3//4, y-h//2), shape[4],
                   (x+w*3//4, y-1), (x+w//5, y)], ramp[2])
        self.line([(x+w//3, y-h+1), (x+w*3//4-1, y-h+2)], ramp[4])
        for _ in range(w*h//105):
            u = self.rng.randrange(x+w//4, x+w*3//4)
            v = self.rng.randrange(y-h//2, y)
            self.box(u, v, self.rng.randint(1, 3), 1, self.rng.choice(ramp[1:4]))

    def urn(self, x, y, w, h, ramp=TEAL):
        for j in range(h-2):
            v = (j+.5)/(h-2)*2-1
            radius = max(2, round(w*.5*sqrt(1-v*v*.85)))
            for u in range(-radius, radius+1):
                t = u/radius
                light = 29-16*(t+.22)**2-8*v-6*v*v
                if j == h//2:
                    light += 5
                if abs(t+.5) < .18 and -.6 < v < .1:
                    light += 11
                if abs(u) == radius:
                    light = 5
                self.box(x+u, y-h+2+j, 1, 1, joinery.tone(ramp, light))
        self.oval(x-w//3, y-h, w*2//3, 5, ramp[0])
        self.oval(x-w//3+1, y-h+1, w*2//3-2, 3, ramp[4])
        self.oval(x-w//3+2, y-h+2, w*2//3-4, 2, ramp[0])

    def shoots(self, x, y, height, width, ramp=REED, blooms=None, count=12):
        for _ in range(count):
            u = self.rng.randint(-width//2, width//2)
            h = self.rng.randint(max(3, height//3), height)
            dy = self.rng.randint(-3, 2)
            self.line([(x+u//2, y+dy), (x+u, y+dy-h)], self.rng.choice(ramp[1:]))
            if blooms:
                self.oval(x+u-2, y+dy-h-2, 5, 4, blooms[2])
                self.oval(x+u-2, y+dy-h-2, 3, 2, blooms[4])
                self.box(x+u, y+dy-h, 1, 1, GOLD[3])
