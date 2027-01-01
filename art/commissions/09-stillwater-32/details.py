"""Individual tobi-ishi, bamboo and garden stones."""
from math import sin, cos, pi
from locale_pixels import Pixels, STONE
from grove import GREEN, PINE, plume, shade
from joinery import tone

CULM=('#142f31','#28513c','#65813e','#afbd51','#ecdf92')


GOLDEN=('#413326','#76552b','#b88937','#e8bf54','#fff197')
BLACK=('#151527','#272239','#4b3947','#886354','#b4926c')
JADE=('#142739','#1c4649','#34745c','#73af79','#b6df8d')
# Each culm has its own root position, height, bend, and diameter.
BAMBOO={
    'bamboo_thicket':(CULM,[(-32,115,-11,7),(-17,143,-6,9),(-5,106,2,6),(8,134,7,8),(22,93,15,6)]),
    'bamboo_spray':(CULM,[(-14,83,-18,5),(-2,117,7,6),(10,74,18,5)]),
    'bamboo_high_jade':(JADE,[(-18,154,-4,9),(1,171,7,10),(16,113,16,7)]),
    'bamboo_windswept':(CULM,[(-22,131,59,7),(-7,106,48,6),(9,80,32,6)]),
    'bamboo_gold':(GOLDEN,[(-20,88,-17,6),(-7,126,-8,8),(7,95,10,7),(19,61,14,5)]),
    'bamboo_black':(BLACK,[(-13,150,-24,8),(7,119,5,7)]),
    'bamboo_sasa':(JADE,[(-24,36,-12,4),(-14,54,-4,5),(-3,43,0,4),(10,56,11,4),(20,30,9,4)]),
    'bamboo_solitary':(CULM,[(-4,147,-30,10)])
}


def bamboo(p,name):
    ramp,stems=BAMBOO[name]
    shade(p,16+len(stems)*5,10)
    for i,(x,h,lean,w) in enumerate(stems):
        interval=max(10,round(w*2.7))
        start=p.rng.randrange(interval)
        def center(j):
            return x+round(lean*(j/h)**1.55)
        for j in range(h):
            u=center(j)
            for k in range(w):
                v=11+21*sin(pi*k/w)-11*k/w+3*sin(j*.22)-i%3*2
                p.box(u+k,-j,1,1,tone(ramp,v+p.rng.uniform(-2,2)))
            if (j+start)%interval==0:
                p.box(u-1,-j,w+2,2,ramp[0])
                p.box(u,-j,w,1,ramp[3])
                p.box(u+1,-j,2,1,ramp[4])
        for j in range(h-3,h//3,-interval):
            u=center(j)+w//2
            sign=p.rng.choice([-1,1])
            directions=[sign,-sign] if j>h*.8 else [sign]
            for direction in directions:
                length=p.rng.randint(12,24) if h<60 else p.rng.randint(18,37)
                p.line([(u,-j),(u+direction*10,-j-10),(u+direction*length,-j-15)],PINE[1],2)
                for k in range(14):
                    t=p.rng.uniform(.2,1)
                    a=u+round(direction*length*t)
                    b=-j-round(15*t**.6)
                    dx=direction*p.rng.randint(6,17)
                    dy=p.rng.randint(-10,18)+(5 if name=='bamboo_windswept' else 0)
                    level=p.rng.randint(2,5)+(j==h-3)
                    leaves=PINE if ramp in (JADE,BLACK) else GREEN
                    mid=a+dx//2
                    tip=b+dy//2
                    p.poly([(a,b),(mid-direction,tip-5),(a+dx,b+dy),(mid+direction,tip+1)],leaves[level-2])
                    p.poly([(a,b),(mid-direction,tip-4),(a+dx,b+dy),(mid,tip)],leaves[level])
                    p.line([(a,b),(mid-direction,tip-4)],leaves[level+2])
    for x,_,_,w in stems:
        plume(p,x+w//2,0,7,4,GREEN)


def stone(p,x,y,w,h,tall=False):
    points=[]
    for i in range(11):
        angle=i*2*pi/11
        radius=p.rng.uniform(.72,1)
        points.append((x+round(w*radius*cos(angle)),y+round(h*radius*sin(angle))))
    p.shadow(x-w-1,y-h+4,w*2+2,h*2+1)
    for j in (3,2,1,0):
        p.poly([(u,v+j) for u,v in points],STONE[[2,1,1,0][j]])
    center=(x-w//4,y-h//3)
    tint=p.rng.randint(-5,4)
    for i,a in enumerate(points):
        b=points[(i+1)%len(points)]
        level=[15,17,21,24,26,29,32,30,28,22,17][i] if tall else p.rng.randint(23,27)
        level+=tint
        p.poly([a,b,center],tone(STONE,level))
        p.line([a,b],tone(STONE,level+9 if i>4 else level-7))
    for _ in range(w*h//3):
        u=p.rng.randint(-w,w)
        v=p.rng.randint(-h,h)
        if (u/w)**2+(v/h)**2<.62:
            p.box(x+u,y+v,p.rng.randint(1,2),1,tone(STONE,p.rng.randint(16,32)))
    if tall:
        for dx in [-w//2,0,w//3]:
            plume(p,x+dx,y-h+abs(dx)//2,w//3,4,GREEN,.4)


def detail(name):
    if name.startswith('step'):
        p=Pixels((32,32),(16,16),name)
        index=int(name[-1])-1
        w,h=[(14,8),(11,11),(13,9),(14,11),(10,8),(14,7)][index]
        stone(p,0,-2,w,h)
        if index%2==0:
            for _ in range(18):
                u=p.rng.randint(-w+2,-w//3)
                v=round(-h*.85-2+abs(u)*.38)+p.rng.randrange(4)
                p.box(u,v,2,2,GREEN[2])
                p.box(u,v,1,1,GREEN[p.rng.randint(4,7)])
        return p.image,(16,16)
    p=Pixels((288,264),(144,232),name)
    if name.startswith('bamboo'):
        bamboo(p,name)
    elif name=='standing_stone':
        shade(p,30,8)
        stone(p,6,-25,15,31,True)
        stone(p,-10,-10,14,13)
        plume(p,-3,-1,16,5,GREEN,.5)
    else:
        shade(p,39,10)
        stone(p,-9,-22,21,24,True)
        stone(p,14,-12,17,14,True)
        stone(p,-25,-6,12,8)
        plume(p,-12,0,13,5,PINE,1)
    a,b,c,d=p.image.getbbox()
    assert min(a,b)>0 and c<p.image.width and d<p.image.height
    return p.image.crop((a,b,c,d)),(p.x-a,p.y-b)

