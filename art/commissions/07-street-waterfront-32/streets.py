"""Engawa's everyday street fixtures, drawn directly into 32 px-per-cell canvases."""
from math import sin
from materials import (Pixels, edging, worktop, screw, value, CEDAR, TEAL, STEEL,
                       CREAM, LEAF, RED, GOLD, BLUE, INK)
from displays import produce, seafood

CLOTH={
    'produce':TEAL,'fish':BLUE,'fruit':RED,'tea':GOLD
}


def shadows(p,w,h):
    p.oval(3,h-7,w-6,7,'#29324140')
    p.oval(7,h-6,w-13,4,'#28303e30')


def crate_form(p,x,y,w,kind,stock):
    edging(p,x,y+8,w,13,CEDAR,'wood')
    worktop(p,x,y,w,7,CEDAR)
    p.box(x+3,y+3,w-6,4,CEDAR[0])
    for u in range(x+3,x+w-2,5):
        p.box(u,y+11,1,7,CEDAR[1])
        p.box(u+1,y+11,1,5,CEDAR[3])
    screw(p,x+2,y+17,CEDAR)
    screw(p,x+w-4,y+17,CEDAR)
    p.tag(x+w//2-3,y+12,TEAL)
    if kind=='fish':
        for u in range(x+3,x+w-15,9):
            seafood(stock,u,y+2)
    else:
        for u in range(x+3,x+w-7,6):
            palette=LEAF if kind=='produce' else RED if u%3 else GOLD
            produce(stock,u,y+1-(u%2)*2,palette,'leaf' if kind=='produce' else 'fruit')


def stall(kind):
    p,g=Pixels((94,95),29),Pixels((94,95),63)
    w,h=p.im.size
    p.oval(8,84,81,10,'#2b343943')
    for x in (9,77):
        edging(p,x,18,7,68,CEDAR,'wood')
        p.box(x+2,39,1,36,CEDAR[3])
        screw(p,x+3,46,CEDAR)
    edging(p,5,64,84,24,CEDAR,'wood')
    panel=TEAL if kind in ('produce','fish') else CEDAR
    for x in (11,36,61):
        edging(p,x,69,21,14,panel,'wood')
        p.box(x+2,73,17,1,panel[3])
    worktop(p,3,54,88,9,CEDAR)
    if kind=='tea':
        for x,ramp in [(16,TEAL),(34,CREAM),(56,BLUE)]:
            p.oval(x,49,17,13,ramp[0])
            p.oval(x+1,48,15,11,ramp[2])
            p.oval(x+3,49,6,7,ramp[3])
            p.oval(x+4,46,9,5,ramp[4])
            p.box(x+5,48,6,2,ramp[1])
            p.box(x+6,54,5,3,CREAM[4])
    else:
        for x in (12,49):
            crate_form(p,x,44,33,kind,g)
    # Separate awning stripes across a pitched top and drooping scallops.
    for y in range(26):
        off=max(0,11-y//2)
        for x in range(off,94-off):
            band=(x-off)//10
            ramp=CREAM if band%2 else CLOTH[kind]
            t=3.3-.062*y+.28*sin((x-off)%10/9*3.14)
            if (x-off)%10 in (0,9): t-=.46
            p.box(x,y,1,1,value(ramp,t+.06*sin(x*2.5+y*.3)))
    p.line([(11,1),(82,1)],CREAM[4])
    for x in range(0,93,10):
        ramp=CREAM if x//10%2 else CLOTH[kind]
        p.oval(x,22,min(11,94-x),12,ramp[0])
        p.oval(x+1,22,min(9,93-x),10,ramp[2])
        p.box(x+1,24,min(8,93-x),2,ramp[3])
        p.box(x+2,29,min(6,92-x),1,ramp[1])
    edging(p,35,70,24,11,CEDAR)
    p.line([(40,74),(49,74),(52,76)],CREAM[4])
    p.box(38,78,13,1,CREAM[3])
    for x in (10,80):
        screw(p,x,82,CEDAR)
    if kind=='tea':
        lantern(p,71,29,10,18)
    return (p.im,g.im) if g.im.getbbox() else (p.im,None)


def bench(stone=False):
    p=Pixels((64,39),84)
    w,h=p.im.size
    shadows(p,w,h)
    ramp=STEEL if stone else CEDAR
    for x in (8,48):
        edging(p,x,21,9,15,ramp,'wood' if not stone else 'enamel')
        screw(p,x+3,31,ramp)
    if not stone:
        for x in (10,50):
            edging(p,x,3,5,23,STEEL)
        for y in (1,9):
            edging(p,3,y,58,8,CEDAR,'wood')
            for x in (11,30,49):
                screw(p,x,y+3,CEDAR)
    worktop(p,1,17,62,9,ramp)
    for y in (20,24):
        p.box(6,y,52,1,ramp[1])
        p.box(7,y+1,49,1,ramp[3])
    if stone:
        for x,y in [(12,20),(14,19),(45,24),(49,23),(51,23)]:
            p.box(x,y,3,1,TEAL[2])
    return p.im


def vending(navy=False):
    p=Pixels((34,67),11)
    shadows(p,34,67)
    frame=BLUE if navy else RED
    edging(p,2,1,30,63,frame)
    p.line([(2,3),(5,0),(30,0)],frame[3])
    edging(p,5,5,24,7,CREAM)
    p.line([(8,8),(11,7),(14,8),(18,7)],TEAL[2])
    edging(p,5,14,20,32,STEEL)
    p.box(7,16,16,27,INK)
    for row in range(3):
        for j in range(3):
            x,y=7+j*5,17+row*8
            ramp=(TEAL,RED,GOLD,BLUE,CREAM)[(row+j)%5]
            p.box(x+1,y,2,1,ramp[4])
            p.box(x,y+1,4,5,ramp[2])
            p.box(x,y+2,1,3,ramp[3])
            p.box(x+1,y+3,2,1,CREAM[3])
        p.box(7,23+row*8,16,1,STEEL[4])
        for x in (7,12,17):
            p.box(x+1,24+row*8,2,1,RED[3])
    edging(p,26,23,5,13,STEEL)
    p.box(27,25,3,2,TEAL[3])
    p.box(27,31,2,1,STEEL[4])
    edging(p,7,49,21,10,frame)
    p.box(9,51,17,5,INK)
    p.box(12,54,10,2,STEEL[2])
    p.box(9,52,15,1,frame[1])
    for y in (17,34,45):
        p.box(3,y,1,2,STEEL[3])
    return p.im


def postbox():
    p=Pixels((26,42),19)
    shadows(p,26,42)
    edging(p,8,27,10,13,RED)
    edging(p,1,6,24,23,RED)
    worktop(p,1,1,24,6,RED)
    p.box(4,11,18,5,RED[0])
    p.box(5,11,16,1,RED[4])
    p.box(6,14,14,1,INK)
    p.box(10,18,7,1,CREAM[4])
    p.box(10,20,7,1,CREAM[4])
    p.box(13,21,1,4,CREAM[4])
    screw(p,21,22,STEEL)
    p.box(6,24,5,1,RED[1])
    p.box(7,25,2,1,CREAM[3])
    return p.im


def sign(kind):
    w,h=(36,53) if kind=='trail' else (30,39)
    p=Pixels((w,h),43)
    shadows(p,w,h)
    if kind=='trail':
        edging(p,15,3,7,47,CEDAR,'wood')
        for y,head in ((8,True),(22,False)):
            pts=[(2,y+1),(27,y),(35,y+5),(28,y+12),(2,y+11)]
            if not head: pts=[(35-x,v) for x,v in pts]
            p.poly(pts,CEDAR[0])
            p.line([(4,y+2),(26,y+2),(32,y+5)],CEDAR[4])
            p.box(5,y+4,22,5,CEDAR[2])
            p.box(8,y+5,17,1,CREAM[4])
            p.box(8,y+7,8,1,CREAM[3])
            screw(p,17,y+8,CEDAR)
    else:
        p.line([(6,5),(3,35)],CEDAR[0],3)
        p.line([(23,5),(27,36)],CEDAR[1],3)
        edging(p,4,2,22,28,CEDAR,'wood')
        edging(p,7,6,16,20,TEAL)
        for y,length in ((9,10),(13,12),(18,9),(21,5)):
            p.box(9,y,length,1,CREAM[4])
        p.box(8,23,9,1,RED[3])
    return p.im


def festive(kind):
    if kind=='string':
        p=Pixels((94,59),19)
        for x in (4,84):
            edging(p,x,2,5,55,CEDAR,'wood')
        p.line([(x,6+round(7*sin(3.14*x/94))) for x in range(7,87)],INK)
        for i,x in enumerate(range(13,83,15)):
            y=round(7*sin(3.14*x/94))
            lantern(p,x,8+y,6,17)
        return p.im
    p=Pixels((30,62),23)
    edging(p,3,0,5,59,CEDAR,'wood')
    p.box(5,4,24,2,STEEL[1])
    p.poly([(7,7),(27,7),(27,47),(22,45),(18,47),(7,46)],RED[2])
    for x in range(8,27):
        p.box(x,8,1,36,value(RED,1.7+.75*sin(x*.64)**2))
    p.box(8,8,1,37,RED[4])
    p.oval(12,13,10,10,CREAM[4])
    p.box(16,15,2,6,RED[2])
    for y in (29,34,40):
        p.box(11,y,11-(y%3),1,CREAM[3])
    p.line([(9,44),(18,44),(27,45)],RED[4])
    return p.im


def lantern(p,x,y,radius,height):
    p.line([(x,y-4),(x,y)],STEEL[0])
    for v in range(height):
        span=round(radius*(1-((v-height/2)/(height/2+1))**2)**.5)
        for u in range(-span,span+1):
            t=3.3-1.5*((u+span*.35)/max(1,span))**2-.7*(v%4==3)
            p.box(x+u,y+v,1,1,value(RED,t))
    p.box(x-3,y,7,2,INK)
    p.box(x-2,y+height-1,5,2,INK)
    p.box(x,y+height+1,1,2,RED[3])


def picnic():
    p=Pixels((57,33),55)
    p.poly([(3,6),(48,1),(55,24),(10,31)],RED[0])
    for y in range(3,30):
        shift=y//4
        for x in range(5+shift,49+(y//6)):
            if y<6 and x<16 or y>26 and x>36:
                continue
            p.box(x,y,1,1,CREAM[3] if (x//4+y//4)%2 else RED[2])
    for x in range(12,45,3):
        p.box(x,28,1,3,CREAM[3])
    worktop(p,20,5,19,7,CEDAR)
    edging(p,20,12,19,11,CEDAR,'wood')
    p.line([(23,7),(27,2),(32,2),(36,7)],CEDAR[4])
    p.box(28,14,3,4,GOLD[3])
    return p.im
