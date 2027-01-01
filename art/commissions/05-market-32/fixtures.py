"""Fitted cabinetry and hand-drawn merchandise at 32 source pixels per tile."""
from build_study import bottle, apple, mikan, chiller, produce
from materials import (Pixels, edging, worktop, screw, mix, value, CEDAR, TEAL,
                       STEEL, CREAM, LEAF, RED, GOLD, BLUE, INK)

STOCK=(RED,TEAL,GOLD,BLUE,LEAF,CREAM)


def stack(p,x,y,w,ramp):
    edging(p,x,y-10,w,10,ramp,'card')
    p.box(x+2,y-8,w-5,2,CREAM[4])
    p.box(x+2,y-5,w-6,1,CREAM[1])
    p.box(x+w-4,y-4,2,2,ramp[4])
    p.line([(x+2,y-2),(x+w-3,y-2)],ramp[1])


def chip(p,x,y,ramp,w=10):
    p.poly([(x,y-2),(x+2,y-6),(x+1,y-11),(x+w-3,y-12),
            (x+w-2,y-9),(x+w-1,y-3),(x+w-2,y-1),(x+1,y-1)],ramp[0])
    p.poly([(x+1,y-3),(x+3,y-6),(x+2,y-10),(x+w-3,y-11),
            (x+w-2,y-4),(x+w-3,y-2)],ramp[2])
    p.line([(x+2,y-10),(x+w-4,y-11)],ramp[4])
    p.oval(x+3,y-8,max(3,w-6),4,ramp[4])
    p.box(x+4,y-6,2,2,ramp[3])
    p.box(x+2,y-3,w-5,1,ramp[1])


def bun(p,x,y,loaf):
    w=13 if loaf else 8
    for oy,color in [(0,CEDAR[0]),(-1,CEDAR[2]),(-2,GOLD[3])]:
        p.oval(x,y-5+oy,w+(oy==-1),6,color)
    p.line([(x+2,y-6),(x+4,y-7),(x+5,y-7)],GOLD[4])
    for u in range(3,w-2,4):
        p.line([(x+u,y-7),(x+u+1,y-5)],CEDAR[1])


def tray(p,x,y,w,ramp,fish=False):
    edging(p,x,y-8,w,8,CREAM)
    p.box(x+2,y-6,w-4,4,BLUE[1] if fish else ramp[1])
    if fish and w>=11:
        p.poly([(x+2,y-4),(x+5,y-6),(x+w-5,y-6),(x+w-3,y-7),
                (x+w-3,y-3),(x+w-6,y-4),(x+4,y-3)],BLUE[3])
        p.box(x+4,y-5,1,1,BLUE[0])
        p.box(x+6,y-5,w-10,1,BLUE[4])
    else:
        p.box(x+2,y-5,w-5,3,ramp[3])
        p.box(x+3,y-6,w-7,1,ramp[4])
    p.box(x+w-5,y-4,3,2,CREAM[4])
    p.box(x+w-4,y-4,1,1,RED[2])


def merchandise(p,x,y,w,row,kind,finish):
    u=x+2
    index=0
    while u<x+w-6:
        ramp=STOCK[(row*2+index+(2 if finish=='autumn' else 0))%len(STOCK)]
        span=8
        if kind=='storage':
            span=min(w+x-u-1,13+index%2*4)
            if span<6:
                break
            stack(p,u,y,span,CEDAR)
            p.box(u+span//2,y-9,3,5,CREAM[3])
            p.box(u+2,y-4,5,2,CREAM[4])
        elif kind=='bakery':
            span=13 if row else 8
            if u+span>=x+w:
                break
            bun(p,u,y,row>0)
        elif kind=='food':
            span=12
            if u+span>=x+w:
                break
            tray(p,u,y,span,ramp,row==1)
        elif kind=='drinks':
            shape=('tea','milk','can','juice','soda')[(row+index)%5]
            bottle(p,u,y,ramp,shape)
        elif kind=='rice':
            span=10
            p.poly([(u,y-2),(u+1,y-7),(u+3,y-10),(u+8,y-10),(u+9,y-7),
                    (u+10,y-2),(u+8,y),(u+1,y)],GOLD[1])
            p.oval(u+1,y-9,8,8,CREAM[3])
            p.box(u+2,y-8,5,1,CREAM[4])
            p.box(u+3,y-6,5,3,RED[2])
            p.box(u+4,y-5,3,1,CREAM[4])
        elif kind=='magazine':
            span=7
            edging(p,u,y-10+(index%3),7,10-index%3,ramp)
            p.box(u+2,y-7,3,2,CREAM[4])
            p.box(u+2,y-3,4,1,ramp[1])
        elif (row+index)%3==0 or kind in ('endcap','seasonal'):
            span=10
            if u+span>=x+w:
                break
            chip(p,u,y,ramp)
        else:
            stack(p,u,y,8,ramp)
        j=1 if (index+row)%4 else 3
        u+=span+j
        index+=1


def cooler_look(layers,finish):
    if finish!='ivory':
        return layers
    # Replace the enamel header only. Glass, shelves and stock retain their materials.
    shell,goods,trim=layers
    shell=shell.copy()
    from PIL import ImageDraw
    draw=ImageDraw.Draw(shell)
    for y in range(12):
        for x in range(shell.width):
            px=shell.getpixel((x,y))
            if px[3]==255 and px[1]>px[0] and px[1]>px[2]:
                draw.point((x,y),fill=value(CREAM,px[1]/55))
    return shell,goods,trim


def cabinetry(w,h,face,kind,finish):
    if kind=='drinks' and face=='south':
        a,g,t=cooler_look(chiller(),finish)
        return {'shell':a,'merchandise':g,'trim':t}
    p,g,t=Pixels((w,h)),Pixels((w,h),196),Pixels((w,h),41)
    chilled=kind in ('drinks','food')
    timber=kind not in ('storage','food','drinks')
    panel=CREAM if finish=='ivory' else STEEL if not timber else TEAL
    shelf=CEDAR if timber else STEEL
    side=face in ('east','west')
    back=face=='north' and kind!='aisle'
    p.box(4,h-5,9,5,INK)
    p.box(w-13,h-5,9,5,INK)
    if side:
        # Direct side elevation. The long footprint runs away from the player.
        exposed=face=='west'
        x0,x1=(2,w-10) if exposed else (9,w-2)
        p.poly([(1,12),(7,4),(w-2,0),(w-1,h-10),(w-8,h-7),(1,h-6)],panel[0])
        edging(p,2,10,w-4,h-17,panel,'wood' if timber else 'enamel')
        p.box(x0,17,x1-x0,h-26,INK)
        worktop(p,1,4,w-2,7,shelf)
        for i,y in enumerate(range(29,h-9,16)):
            p.box(x0,y-4,x1-x0,4,panel[1])
            p.box(x0,y,x1-x0,4,shelf[2])
            p.box(x0,y,x1-x0,1,shelf[4])
            merchandise(g,x0,y,x1-x0,i,kind,finish)
            p.tag(x0+3,y+2,TEAL)
        for y in range(20,h-11,5):
            screw(p,w-6 if exposed else 4,y,panel)
        if chilled:
            t.box(w-10 if exposed else 7,16,2,h-27,STEEL[3])
            t.line([(x0+2,25),(x1-3,16)],'#d7f2de7a')
        return {'shell':p.im,'merchandise':g.im,'trim':t.im}
    edging(p,1,5,w-2,h-11,panel,'wood' if timber else 'enamel')
    if timber:
        worktop(p,0,1,w,6,CEDAR)
        p.box(1,9,w-2,2,CEDAR[1])
    else:
        edging(p,0,1,w,10,shelf)
        p.box(5,4,w-10,2,shelf[3])
    if back:
        edging(p,4,13,w-8,h-21,panel,'wood' if timber else 'enamel')
        for x in (7,w-9):
            for y in range(17,h-10,12):
                screw(p,x,y,panel)
        for y in (h-15,h-12):
            for x in range(10,w-9,4):
                p.box(x,y,2,1,panel[0])
        if chilled:
            p.tag(w-16,17,TEAL)
        return {'default':p.im}
    inset=17 if chilled else 13
    p.box(4,inset,w-8,h-inset-9,INK)
    p.box(6,inset+1,w-12,h-inset-11,STEEL[1] if chilled else CEDAR[1] if timber else STEEL[1])
    for y in range(inset+3,h-9,4):
        p.box(7,y,w-14,1,STEEL[2] if chilled else CEDAR[0] if timber else STEEL[0])
    count=2 if kind in ('rice','magazine','seasonal','endcap','bakery') else 3
    step=(h-inset-9)//count
    for row in range(count):
        y=inset+(row+1)*step-2
        p.box(5,y-4,w-10,3,shelf[1])
        p.box(4,y,w-8,4,shelf[0])
        p.box(5,y,w-10,1,shelf[4])
        p.box(5,y+1,w-10,2,shelf[2])
        for x in range(8,w-9,12):
            p.tag(x,y+1,RED if (x+row)%3 else TEAL)
        merchandise(g,5,y,w-10,row,kind,finish)
    if kind in ('endcap','seasonal'):
        header=RED if finish=='autumn' else GOLD if finish=='promotion' else TEAL
        edging(p,4,1,w-8,10,header)
        p.line([(8,4),(13,4),(15,6),(22,6)],CREAM[4])
        p.box(w-13,4,5,3,CREAM[4])
    if kind=='aisle':
        p.frame(6,2,w-12,6,TEAL)
        for x in range(12,w-10,13):
            p.tag(x,3,RED if face=='south' else BLUE)
    if chilled:
        for x in (3,w//2-1,w-5):
            t.box(x,13,2,h-22,STEEL[0])
            t.box(x+1,13,1,h-22,STEEL[3])
        for x in (7,w//2+4):
            t.poly([(x,20),(x+12,15),(x+16,15),(x,23)],'#e6f7e46a')
            t.line([(x,39),(x+6,34)],'#c7e8d844')
            t.box(x+15,34,2,10,STEEL[0])
            t.box(x+15,34,1,9,STEEL[4])
        for x in range(9,w-8,3):
            p.box(x,h-8,1,2,STEEL[0])
    else:
        for x in (2,w-5):
            for y in range(inset+2,h-9,6):
                screw(p,x,y,shelf)
    return {'shell':p.im,'merchandise':g.im,'trim':t.im}


def open_display(w,h,face,kind,finish):
    if kind=='produce' and face in ('south','north'):
        a,g,t=produce()
        if finish=='vegetables':
            crop=Pixels((w,h))
            for x,y in ((11,12),(20,11),(8,17),(16,17),(23,18),(12,23),(21,24)):
                cabbage(crop,x,y)
            for x,y in ((37,13),(45,13),(51,16),(35,20),(42,19),(47,23),(52,22)):
                carrot(crop,x,y)
            g=crop.im
        if face=='north':
            # The opposite shopper-facing edge has its own front price strips.
            edge=Pixels((w,h))
            edge.frame(1,28,62,5,CEDAR)
            edge.frame(31,13,3,18,CEDAR)
            edge.tag(11,29,TEAL)
            edge.tag(47,29,GOLD)
            t=edge.im
        return {'shell':a,'merchandise':g,'trim':t}
    p,g,t=Pixels((w,h)),Pixels((w,h),463),Pixels((w,h))
    cold=kind in ('seafood','freezer')
    shell=(CREAM if finish=='ivory' else STEEL) if cold else CEDAR
    side=face in ('east','west')
    stepped=27 if side else 18
    y=h-stepped-22
    if kind=='crate':
        y=h-26
        stepped=12
    edging(p,1,y+7,w-2,h-y-11,shell,'enamel' if cold else 'wood')
    worktop(p,0,y,w,stepped,shell)
    p.box(4,h-4,w-8,3,INK)
    if kind=='freezer' and finish=='closed':
        edging(p,3,y+2,w-6,stepped-2,TEAL,'glazed')
        p.line([(5,y+stepped-4),(12,y+4),(w-9,y+4)],STEEL[4])
        p.line([(w//2,y+4),(w//2,y+stepped-3)],STEEL[1])
        p.box(w//2-7,y+stepped-3,4,2,STEEL[4])
        p.box(w//2+4,y+stepped-3,4,2,STEEL[4])
        return {'default':p.im}
    bins=2 if w>=58 else 1
    for i in range(bins):
        x=4+i*(w-8)//bins
        span=(w-8)//bins
        p.poly([(x,y+7),(x+3,y+3),(x+span-3,y+3),(x+span-1,y+7),
                (x+span-1,y+stepped-1),(x,y+stepped-1)],TEAL[0] if cold else CEDAR[0])
        p.line([(x,y+7),(x+3,y+3),(x+span-3,y+3)],shell[3])
        if kind=='seafood':
            for v in range(y+6,y+stepped,2):
                for u in range(x+2,x+span-2,4):
                    p.box(u+p.rng.randrange(2),v,2,1,p.rng.choice((STEEL[2],STEEL[3],BLUE[2],BLUE[3])))
            for j,v in enumerate(range(y+10,y+stepped+1,7)):
                tray(g,x+2+j%2,v,min(16,span-3),BLUE,True)
                if span>29:
                    tray(g,x+span-14,v,12,BLUE,True)
        elif kind=='freezer':
            for v in range(y+6,y+stepped-4,6):
                for j,u in enumerate(range(x+2,x+span-8,10)):
                    tray(g,u,v+7,9,STOCK[(j+i)%len(STOCK)])
        elif finish!='empty':
            for v in range(y+5,y+stepped-4,6):
                for j,u in enumerate(range(x+1,x+span-6,7)):
                    if finish=='vegetables':
                        if i==0:
                            cabbage(g,u,v)
                        else:
                            carrot(g,u,v)
                    elif i:
                        mikan(g,u,v)
                    else:
                        apple(g,u,v,RED if j%3 else LEAF)
        t.tag(x+span//2-3,y+stepped-1,GOLD if i else RED)
    edging(t,1,y+stepped,w-2,5,shell,'enamel' if cold else 'wood')
    if bins==2 and not cold:
        edging(t,w//2-1,y+4,3,stepped-1,CEDAR)
    if cold:
        for x in range(6,w-4,4):
            p.box(x,h-8,2,2,STEEL[0])
            p.box(x,h-8,1,1,STEEL[3])
        t.line([(2,y+7),(5,y+3),(w-6,y+3),(w-3,y+7)],'#bfddd296')
    else:
        for x in (4,w-8):
            screw(p,x,h-7,CEDAR)
    return {'shell':p.im,'merchandise':g.im,'trim':t.im}


def cabbage(p,x,y):
    p.oval(x,y,9,8,LEAF[0])
    for u,v,t in [(0,2,1),(1,0,2),(4,1,2),(3,3,3)]:
        p.oval(x+u,y+v,5,4,LEAF[t])
        p.box(x+u,y+v,2,1,LEAF[t+1])
    p.line([(x+2,y+4),(x+4,y+5),(x+6,y+4)],LEAF[1])


def carrot(p,x,y):
    p.poly([(x,y),(x+3,y-1),(x+7,y+4),(x+6,y+5),(x+3,y+4)],RED[1])
    p.line([(x+1,y),(x+6,y+3)],GOLD[2],2)
    p.box(x+2,y,2,1,GOLD[4])
    p.line([(x+1,y),(x-1,y-2),(x-2,y)],LEAF[3])
