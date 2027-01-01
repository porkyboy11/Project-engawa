"""Branch silhouettes and flowering plants for Bloom Lane."""
from math import sin, cos, pi
from grove import GREEN, PINE, LILAC, PINK, BLUE, AMBER, PLUM, WHITE, RED, shade, limb, plume, colors

JADE = colors('142a36 193945 205451 29735c 429562 6eb660 99d269 badf75 e1f697 fffff1')
PEACH = colors('402135 713045 a34b54 d06458 ef8563 ffa27a ffb88b ffd5a8 ffe8c4 fff9de')


def blossom(p,x,y,c,r=3):
    for i in range(5):
        a = 2*pi*i/5-.4
        u,v = x+round(cos(a)*r*.8),y+round(sin(a)*r*.7)
        p.oval(u-r//2,v-r//2,r+1,r+1,c[2])
        p.oval(u-r//2,v-r//2,r,r,c[5+(v<=y)+(u<x)])
        p.box(u-1,v-1,1,1,c[9])
    p.box(x-1,y,3,2,AMBER[4])
    p.box(x-1,y,2,1,AMBER[9])


def cascade(p,x,y,length,c):
    for dx in range(-3,4,3):
        h=length-p.rng.randrange(0,length//2+1)
        for i in range(h):
            u=x+dx+round(1.6*sin(i*.23+dx))
            r=round(2*(1-i/h))
            t=p.rng.randint(2,5)+(dx<0)+(i>h*.6)
            p.box(u-r,y+i,r*2+1,2,c[t-2])
            p.box(u-r,y+i,r+1,1,c[t])
            if i%3==0:
                p.box(u-r,y+i,1,1,c[t+2])


def spray(p,x,y,h,c):
    for i in range(11):
        dx=p.rng.randint(-h//2,h//2)
        height=p.rng.randint(h//2,h)
        for j in range(height):
            t=j/height
            u=x+round(dx*t**1.6)
            w=round(2*sin(pi*t))
            p.box(u-w,y-j,2*w+1,2,c[1])
            p.box(u-w,y-j,w+1,1,c[round(2+4*t)+i%2])


def shrub(p,x,y,size,c):
    for i in range(5):
        u=x+(i-2)*size//3
        v=y-size//2+abs(i-2)*2
        plume(p,u,v,size//2,size//3,PINE,.4)
    for i in range(9):
        u=x+p.rng.randint(-size,size)
        v=y-p.rng.randint(4,size)+abs(u-x)//4
        plume(p,u,v,5,4,c,.7)
        for j in range(3):
            blossom(p,u+p.rng.randint(-4,3),v+p.rng.randint(-3,1),c,2)


# Endpoint, spread and depth of each flowering bough, back to front.
TREES={
 'golden_ginkgo':(AMBER,[(0,144,22,29),(-22,119,28,23),(24,112,26,30),(-39,89,26,18),(37,79,32,22),(-8,93,33,26),(-24,65,31,16),(15,58,27,14)]),
 'silk_wisteria':(PINE,[(20,122,34,20),(-22,111,36,19),(56,102,31,13),(-58,86,29,16),(8,91,42,18),(45,74,30,14),(-22,68,29,14)]),
 'coral_plum':(PEACH,[(-45,94,27,16),(28,123,26,21),(-8,117,24,16),(62,100,23,15),(16,88,33,18),(-53,66,25,14),(-18,78,21,14),(47,65,23,12)]),
 'island_mikan':(GREEN,[(6,90,30,22),(-30,72,24,18),(32,68,25,20),(-12,58,30,22),(17,40,23,12),(-31,35,19,11)]),
 'rain_willow':(JADE,[(-34,126,29,15),(9,141,32,17),(42,121,29,18),(-57,103,23,13),(-7,113,37,17),(59,93,22,12),(-28,89,24,12)])
}


def tree(p,name):
    palette,boughs=TREES[name]
    shade(p,65,17)
    for dx in [-23,-13,12,20]:
        limb(p,[(0,-12),(dx//2,-3),(dx,1)],8)
    bend=12 if name in ('coral_plum','silk_wisteria') else -6
    limb(p,[(0,0),(-4,-22),(bend,-46),(0,-76),(8,-boughs[0][1])],17)
    for x,h,w,d in boughs:
        limb(p,[(-3,-25),(bend,-39),(x//2,-h+19),(x,-h)],8)
        limb(p,[(x//2,-h+19),(x,-h+12),(x+w//2,-h)],4)
    for x,h,w,d in boughs:
        if name in ('rain_willow','silk_wisteria'):
            for u in range(x-w,x+w,6):
                cascade(p,u,-h,p.rng.randint(36,79 if name=='rain_willow' else 59),
                        JADE if name=='rain_willow' else LILAC)
        for dx,dy in [(-.52,.12),(.47,.19),(0,-.3)]:
            plume(p,x+round(dx*w),-h+round(dy*d),round(w*.66),round(d*.86),palette,.4-dy+h/120-.8)
        if name=='island_mikan':
            for _ in range(9):
                u,v=x+p.rng.randint(-w,w),-h+p.rng.randint(-3,d)
                p.oval(u-3,v-3,7,7,RED[1])
                p.oval(u-3,v-3,6,6,RED[5])
                p.oval(u-3,v-3,5,4,RED[7])
                p.box(u-2,v-2,2,1,AMBER[9])
                p.box(u,v-4,3,2,GREEN[5])
        if name=='coral_plum':
            for _ in range(14):
                blossom(p,x+p.rng.randint(-w,w),-h+p.rng.randint(-d//2,d//2),PEACH,2)
    for x in [-15,10]:
        spray(p,x,2,13,GREEN)
    for _ in range(24):
        p.box(p.rng.randint(-36,36),p.rng.randint(-5,6),2,1,p.rng.choice(palette[3:8]))


BEDS={'sea_glass_hydrangea':BLUE,'raspberry_hydrangea':PLUM,'snowball_hydrangea':WHITE,
      'tiger_lily':RED,'moon_lily':WHITE,'cosmos':PINK,'butter_cosmos':AMBER,
      'foxglove':PLUM,'blue_salvia':BLUE,'purple_rain':LILAC,'golden_sedge':AMBER,'sword_fern':JADE}


def bed(p,name):
    c=BEDS[name]
    shade(p,27,8)
    if name=='sword_fern':
        for i in range(15):
            reach=p.rng.randint(-32,32)
            height=p.rng.randint(17,33)
            for j in range(1,32):
                t=j/32
                x=round(reach*t**1.4)
                y=-round(height*t*(2-t)-abs(reach)*.48*t**3)
                p.box(x-1,y,3,2,JADE[2])
                if j%2==0:
                    for sign in (-1,1):
                        dx=round(sign*6*sin(pi*t))
                        dy=round(-3+sign*reach*.15*t)
                        p.line([(x,y),(x+dx,y+dy)],JADE[2],3)
                        p.line([(x,y),(x+dx,y+dy)],JADE[4+j//9],1)
        return
    if name=='golden_sedge':
        for i in range(50):
            x=p.rng.randint(-31,31)
            h=p.rng.randint(16,38)
            points=[(round(x*(.3+.7*(j/20)**2)),round(-h*j/20+abs(x)*.6*(j/20)**4)) for j in range(21)]
            p.line(points,GREEN[2],2)
            p.line(points,p.rng.choice([GREEN[6],GREEN[7],AMBER[6]]))
            if i%4==0:
                u,v=points[-1]
                for j in range(8):
                    p.box(u+j*(1 if x>0 else -1)//2,v-j,2,2,AMBER[5+j//2])
        return
    if 'hydrangea' in name:
        shrub(p,0,0,24,c)
        shrub(p,-14,2,13,c)
        return
    for x in [-15,12,0]:
        spray(p,x,0,p.rng.randint(16,28),GREEN)
    for i in range(10):
        x=i*5-23
        y=-p.rng.randint(23,42)+abs(x)//3
        u=x+p.rng.randint(-4,4)
        p.line([(x//2,0),(x,y//2),(u,y)],GREEN[2],2)
        p.line([(x//2,0),(x,y//2),(u,y)],GREEN[6])
        if 'cosmos' in name:
            blossom(p,u,y,c,p.rng.choice([3,4]))
        elif 'lily' in name:
            for dx in (-6,-3,0,3,6):
                p.line([(u,y),(u+dx//2,y-5),(u+dx,y-8+abs(dx))],c[3],3)
                p.line([(u,y),(u+dx//2,y-5),(u+dx,y-8+abs(dx))],c[8 if dx<=0 else 6],2)
            p.box(u-1,y-4,2,3,AMBER[6])
        else:
            for j in range(0,16,2):
                dx=(j//2%2*2-1)*(1+j//6)
                v=y+j
                w=2+j//6
                p.oval(u+dx-w//2,v,w+1,4,c[2])
                p.box(u+dx-w//2,v,w,2,c[7-j//5])
                p.box(u+dx-w//2,v,1,1,c[9])
    spray(p,0,2,13,JADE)

