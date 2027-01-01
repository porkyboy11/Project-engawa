"""Coastal equipment and moored boats with weathered timber and salt-worn paint."""
from math import cos, sin, pi

from materials import (Pixels, edging, worktop, screw, value, CEDAR, TEAL,
                       STEEL, CREAM, LEAF, RED, GOLD, BLUE, INK)
from streets import crate_form

ROPE=('#4e3b38','#896747','#bd9661','#dfbb80','#ffe0a1')


def cleat(p,x,y):
    p.box(x,y+2,8,3,STEEL[0])
    p.box(x+2,y,4,4,STEEL[2])
    p.box(x,y+1,8,1,STEEL[4])


def boat(motor):
    w,h=(119,94) if motor else (78,49)
    p=Pixels((w,h),62)
    y=h-11
    p.oval(4,y-9,w-8,16,'#17343d60')
    for u,v,l in [(5,y,14),(w-25,y+2,14),(21,y+6,18),(w-45,y-3,24)]:
        p.box(u,v,l,1,'#9fc3b580')
        p.box(u+2,v+2,l-3,1,'#78a6ae68')
    hull=[(1,y-26),(15,y-43),(w-22,y-43),(w-2,y-24),(w-14,y-6),
          (w-25,y),(19,y),(8,y-10)]
    p.poly(hull,TEAL[0] if motor else CEDAR[0])
    p.poly([(4,y-25),(18,y-40),(w-23,y-40),(w-5,y-24),(w-17,y-8),
            (w-25,y-4),(19,y-4),(10,y-11)],TEAL[2] if motor else CEDAR[2])
    p.poly([(10,y-25),(21,y-37),(w-25,y-37),(w-11,y-25),(w-22,y-13),
            (22,y-13)],CEDAR[0])
    for v in range(y-35,y-12,3):
        inset=abs(v-(y-25))
        p.box(15+inset//2,v,w-30-inset,2,value(CEDAR,2+(v%5)*.16))
        for x in range(22+inset//2,w-24-inset//2,7):
            p.box(x,v,4,1,CEDAR[3])
    p.line([(5,y-25),(19,y-39),(w-22,y-39),(w-6,y-24)],CREAM[4])
    p.line([(10,y-12),(20,y-6),(w-23,y-6),(w-15,y-9)],TEAL[4] if motor else CEDAR[4])
    p.line([(21,y-3),(w-25,y-3)],RED[2] if motor else CEDAR[1])
    for x in range(22,w-22,7):
        p.box(x,y-7,2,1,STEEL[4])
        p.box(x+2,y-9,1,1,CREAM[3])
    for x in (w//5,w-26): cleat(p,x,y-14)
    if motor:
        edging(p,38,y-51,38,23,CREAM)
        p.poly([(40,y-50),(47,y-55),(76,y-55),(76,y-50)],CREAM[3])
        worktop(p,35,y-61,47,8,TEAL)
        edging(p,41,y-49,22,11,BLUE)
        p.box(44,y-44,7,1,BLUE[4])
        p.line([(46,y-42),(49,y-46),(52,y-46)],BLUE[3])
        p.box(54,y-47,1,7,BLUE[0])
        edging(p,67,y-49,8,17,CREAM)
        p.box(68,y-46,4,6,BLUE[1])
        p.box(70,y-37,3,1,STEEL[1])
        p.line([(57,y-61),(57,y-82)],STEEL[2],2)
        p.line([(58,y-62),(58,y-84)],STEEL[4])
        p.line([(58,y-82),(94,y-40)],STEEL[1])
        p.line([(58,y-82),(28,y-42)],STEEL[2])
        p.poly([(59,y-83),(75,y-78),(59,y-74)],RED[2])
        p.line([(60,y-82),(72,y-79)],RED[4])
        for x in (26,89):
            p.oval(x,y-11,10,11,STEEL[0])
            p.oval(x+2,y-10,6,7,STEEL[2])
            p.oval(x+3,y-8,4,4,TEAL[1])
        for x in (20,94):
            edging(p,x,y-33,11,9,CEDAR,'wood')
    else:
        for x in (24,47):
            edging(p,x,y-36,7,22,CEDAR,'wood')
        p.line([(19,y-16),(57,y-39)],CEDAR[0],3)
        p.line([(19,y-17),(57,y-40)],CEDAR[4])
        p.line([(51,y-37),(58,y-41)],CEDAR[3],4)
        p.line([(13,y-25),(62,y-17)],ROPE[1],2)
        p.line([(13,y-26),(62,y-18)],ROPE[3])
    p.line([(w-22,y-14),(w-12,y-10),(w-8,y+1)],ROPE[0],2)
    p.line([(w-22,y-15),(w-12,y-11),(w-8,y)],ROPE[3])
    return p.im


def dock():
    w,h=76,54
    p=Pixels((w,h),71)
    p.oval(5,40,65,13,'#27394343')
    for x in (5,63):
        edging(p,x,10,8,41,CEDAR,'wood')
    worktop(p,0,15,w,23,CEDAR)
    for y in range(21,39,4):
        p.box(5,y,w-10,1,CEDAR[1])
        p.box(6,y+1,w-12,1,CEDAR[3])
        for x in (8,63):
            screw(p,x,y+2,STEEL)
    for x in (5,63):
        edging(p,x,5,8,41,CEDAR,'wood')
        p.box(x+1,19,6,2,ROPE[4])
        p.box(x+1,21,6,2,ROPE[1])
        p.box(x+1,24,6,1,ROPE[3])
    p.line([(9,22),(17,26),(22,29),(28,29),(30,26)],ROPE[2],2)
    p.line([(9,21),(17,25),(22,28),(28,28),(30,25)],ROPE[4])
    cleat(p,30,23)
    for x,y in ((6,38),(12,39),(32,35),(56,29),(62,33)):
        p.box(x,y,4,1,TEAL[2])
    return p.im


def net():
    p=Pixels((44,23),19)
    p.oval(1,3,42,19,'#31484b66')
    for band in range(-21,27,4):
        for y in range(3,19):
            for x in [band+y,band-y+20]:
                if ((x-22)/20)**2+((y-11)/9)**2<.98:
                    p.box(x,y,1,1,TEAL[2 if (x+y)%3 else 3])
    line=[(2,12),(7,6),(13,4),(19,7),(28,5),(37,8),(41,14),(33,17),(23,16),(14,20),(5,17),(2,12)]
    p.line(line,ROPE[0],2)
    p.line(line,ROPE[3])
    for i,(x,y) in enumerate(line[1:-1:2]):
        p.oval(x-2,y-2,5,5,RED[0])
        p.oval(x-2,y-2,4,4,RED[2] if i%2 else GOLD[3])
        p.box(x-1,y-2,2,1,CREAM[4])
    return p.im


def fish_crate(empty):
    p,g=Pixels((32,26),41),Pixels((32,26),18)
    crate_form(p,0,3,32,'fish',g)
    return p.im,None if empty else g.im


def buoys():
    p=Pixels((33,18),14)
    p.line([(3,10),(8,14),(15,13),(20,16),(32,9)],ROPE[0],2)
    p.line([(3,9),(8,13),(15,12),(20,15),(32,8)],ROPE[3])
    for x,y,ramp in [(1,4,RED),(12,8,GOLD),(23,3,RED)]:
        p.oval(x,y,9,8,ramp[0])
        p.oval(x,y,8,7,ramp[2])
        p.oval(x+1,y,5,4,ramp[3])
        p.box(x+2,y+1,2,1,ramp[4])
        p.box(x+6,y+4,2,1,CREAM[3])
    return p.im


def shells():
    p=Pixels((30,17),15)
    for x,y,r in ((2,8,4),(10,3,5),(17,9,4),(24,5,3)):
        p.oval(x-1,y+r-2,r+4,4,'#6755464a')
        p.oval(x,y,r+3,r+2,CREAM[1])
        p.oval(x,y,r+2,r+1,CREAM[3])
        for u in (-1,1,3):
            p.line([(x+r//2,y+r-1),(x+u+1,y+1)],CREAM[4])
        p.box(x+r//2,y+r,2,1,ROPE[3])
    return p.im


def driftwood():
    p=Pixels((47,25),88)
    p.oval(2,18,44,6,'#5a59464a')
    branches=[(3,18),(14,16),(24,13),(33,15),(43,10)]
    p.line(branches,CEDAR[0],7)
    p.line([(x,y-1) for x,y in branches],ROPE[2],5)
    p.line([(x,y-2) for x,y in branches],CREAM[3],2)
    p.line([(20,13),(15,9),(13,3)],ROPE[1],4)
    p.line([(20,12),(15,8),(13,2)],ROPE[3],2)
    p.line([(30,15),(34,21),(43,22)],ROPE[1],4)
    p.line([(30,14),(34,20),(43,21)],ROPE[3],2)
    for x,y in [(6,17),(12,16),(20,13),(28,14),(37,12)]:
        p.box(x,y,4,1,CEDAR[1])
    p.oval(1,15,6,6,CEDAR[1])
    p.oval(2,15,4,4,ROPE[3])
    p.box(3,17,2,1,ROPE[2])
    return p.im


def parasol(blue):
    p=Pixels((65,68),60)
    w,h=p.im.size
    mid=w//2
    p.oval(14,57,40,10,'#37404455')
    edging(p,mid-2,13,4,48,CEDAR)
    p.oval(mid-7,57,14,6,STEEL[0])
    p.oval(mid-6,56,12,5,STEEL[2])
    colors=(BLUE,CREAM) if blue else (RED,CREAM)
    for v in range(32):
        span=round(v*(.85+v*.005))+1
        span=min(31,span)
        for u in range(-span,span+1):
            band=(4*u//max(1,span))%2
            ramp=colors[band]
            light=3.1-.06*v-.55*(u/span)**2
            if (4*u)%span<3:
                light-=.5
            p.box(mid+u,2+v,1,1,value(ramp,light))
    for x in range(2,63,8):
        ramp=colors[(x//8)%2]
        p.oval(x,30,8,8,ramp[0])
        p.oval(x+1,30,6,7,ramp[2])
        p.box(x+2,30,4,1,ramp[3])
    p.box(mid-1,0,3,4,STEEL[3])
    return p.im


def grass():
    p=Pixels((38,30),81)
    p.oval(6,23,27,6,'#42554542')
    for i in range(29):
        x=p.rng.randrange(3,36)
        height=p.rng.randrange(5,26)
        root=18+(x-18)//2
        ramp=GOLD if i%5==0 else LEAF
        p.line([(root,27),(root+(x-root)//3,26-height//2),(x,27-height)],ramp[0],2)
        p.line([(root,26),(root+(x-root)//3,25-height//2),(x,26-height)],ramp[2 if i%3 else 3])
        if height>17:
            p.box(x-1,26-height,2,3,ramp[4])
    return p.im
