"""Draw original pixels on a 32-pixel placement grid using the Engawa palette."""
from functools import lru_cache
from math import sin

from PIL import Image, ImageColor

from build_study import Pixels, CEDAR, TEAL, STEEL, CREAM, LEAF, RED, GOLD, BLUE, INK


@lru_cache(None)
def rgb(color):
    return ImageColor.getrgb(color) if isinstance(color,str) else color


def mix(a,b,t):
    return tuple(round(x+(y-x)*t) for x,y in zip(rgb(a),rgb(b)))


def value(ramp,t):
    t=max(0,min(3.99,t))
    index=int(t)
    return mix(ramp[index],ramp[index+1],t-index)


def edging(p,x,y,w,h,ramp,material='enamel'):
    """A recessed panel. Draw nicks, grain and glaze directly in source pixels."""
    if w<3 or h<3:
        p.box(x,y,w,h,ramp[1])
        return
    p.poly([(x+2,y),(x+w-3,y),(x+w-1,y+2),(x+w-1,y+h-2),
            (x+w-3,y+h-1),(x+1,y+h-1),(x,y+h-2),(x,y+2)],ramp[0])
    for v in range(2,h-2):
        for u in range(1,w-1):
            t=2.6-.50*v/h-.40*u/w
            if material in ('wood','card'):
                t+=.24*sin(v*1.03+u*.08)+.12*sin(v*2.1+u*.32)
            if material=='glazed':
                t+=.36*sin(u*.22)
            t+=p.rng.uniform(-.09,.09)
            p.box(x+u,y+v,1,1,value(ramp,t))
    p.box(x+2,y+1,w-4,1,ramp[4])
    p.box(x+2,y+2,1,h-5,ramp[3])
    p.box(x+2,y+h-3,w-4,1,ramp[1])
    for i in range(w*h//105):
        u=p.rng.randint(2,w-3) if w>=5 else 1
        v=p.rng.randint(2,h-3) if h>=5 else 1
        stretch=p.rng.randint(2,6) if material in ('wood','card') else 1
        p.box(x+u,y+v,min(stretch,w-u-1),1,value(ramp,p.rng.choice((2.08,2.85,3.03))))


def worktop(p,x,y,w,d,ramp=CEDAR):
    p.poly([(x,y+d),(x+5,y),(x+w-6,y),(x+w-1,y+d),
            (x+w-1,y+d+4),(x,y+d+4)],ramp[0])
    for row in range(1,d):
        inset=max(1,5-row)
        p.box(x+inset,y+row,w-2*inset,1,value(ramp,3.0 if row%4 else 2.65))
        for u in range(inset+3,w-inset-4,8):
            p.box(x+u,y+row,p.rng.randrange(1,4),1,value(ramp,p.rng.choice((2.65,3.14,3.28))))
    p.line([(x+1,y+d),(x+5,y+1),(x+w-6,y+1)],ramp[4])
    p.box(x+1,y+d,w-2,1,ramp[4])
    p.box(x+2,y+d+1,w-4,2,ramp[1])


def screw(p,x,y,ramp=STEEL):
    p.box(x,y,2,2,ramp[0])
    p.box(x,y,1,1,ramp[4])


class FixtureCanvas:
    """Draw a layout described in cell-relative units at native 32 px density."""
    def __init__(self,size,seed=32):
        self.p=Pixels((size[0]*2,size[1]*2),seed)
        self.image=self.p.im
        self.rng=self.p.rng

    def point(self,p):
        return (round(p[0]*2),round(p[1]*2))

    def box(self,x,y,w,h,color):
        self.p.box(2*x,2*y,2*w,2*h,color)

    def line(self,points,color,width=1):
        self.p.line([self.point(point) for point in points],color,max(1,2*width-1))

    def poly(self,points,color):
        points=[self.point(point) for point in points]
        self.p.poly(points,color)
        if len(points)>3 and isinstance(color,str) and len(color)==7:
            a,b=points[0],points[1]
            if abs(a[0]-b[0])>5 and min(a[1],b[1])<max(p[1] for p in points)-3:
                self.p.line([a,b],mix(color,CREAM[4],.28))

    def oval(self,x,y,w,h,color):
        self.p.oval(2*x,2*y,2*w,2*h,color)
        if w>=4 and h>=3 and isinstance(color,str) and len(color)==7:
            self.p.line([(2*x+2,2*y+2),(2*x+4,2*y+1),(2*x+w,2*y+1)],mix(color,CREAM[4],.30))

    def face(self,x,y,w,h,ramp,*,grain=False):
        edging(self.p,2*x,2*y,2*w,2*h,ramp,'wood' if grain else 'enamel')

    def slab(self,x,y,w,depth,ramp):
        worktop(self.p,2*x,2*y,2*w,2*depth,ramp)
