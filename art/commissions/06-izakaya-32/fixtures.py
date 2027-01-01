"""Izakaya hardware drawn at the 32 px placement scale."""
from math import sin, pi

from materials import (Pixels, edging, worktop, screw, value, CEDAR, TEAL,
                       STEEL, CREAM, LEAF, RED, GOLD, BLUE, INK)

WALNUT=('#30242e','#593b3b','#875741','#ba8054','#e4af73')
BRASS=('#45333b','#80603f','#ad874b','#dfb76a','#ffe5a4')
LACQUER=('#352735','#663841','#934b42','#c77452','#efac72')
SAKE=('#443340','#8b625d','#c19c78','#e2c39a','#fff0c4')


def gouges(p,x,y,w,h,ramp,count=5):
    """Dark scratches with a thin, broken light rim from exposed material."""
    if w < 6 or h < 5:
        return
    for _ in range(count):
        u=p.rng.randrange(x+2,x+w-3)
        v=p.rng.randrange(y+1,y+h-2)
        n=min(p.rng.randint(2,6),x+w-u-1)
        p.box(u,v,n,1,ramp[1])
        p.box(u+1,v+1,max(1,n-2),1,ramp[3])
        if n>=4:
            p.box(u+2,v+1,1,1,ramp[4])


def column(p,x,y,w,h,ramp,used=False):
    p.box(x,y,w,h,ramp[0])
    for u in range(1,w-1):
        t=u/(w-1)
        tone=1.1+2.45*sin(t*pi)**.65-.40*t
        p.box(x+u,y+1,1,h-2,value(ramp,tone))
        if u%3==1 and used:
            p.box(x+u,y+3,1,3,ramp[1])
            p.box(x+u,y+h-6,1,2,TEAL[1])
    p.box(x+2,y+1,w-4,1,ramp[4])
    p.box(x+2,y+h-2,w-4,1,ramp[1])


def brass_union(p,x,y,w=9,h=5):
    p.frame(x-w//2,y,w,h,BRASS)
    p.box(x-w//2+2,y+1,w-4,1,BRASS[4])
    p.box(x+1,y+2,2,1,BRASS[1])
    p.box(x-w//2+2,y+h-2,1,1,TEAL[2])


def tap(w,h,facing,kind):
    p=Pixels((w,h),94)
    y=h-10
    x=w//2
    side=facing in ('east','west')
    toward=1 if facing=='east' else -1 if facing=='west' else 0
    triple=kind=='triple_tap'
    positions=[x] if not triple else ([x-7,x,x+7] if side else [x-16,x,x+16])
    tray=w-8 if triple else 26
    left=(w-tray)//2
    p.frame(left,y-4,tray,9,STEEL)
    p.box(left+3,y-3,tray-6,5,STEEL[0])
    for u in range(left+4,left+tray-4,3):
        p.box(u,y-3,1,4,STEEL[2])
        p.box(u,y-3,1,1,STEEL[4])
    p.line([(left+2,y+3),(left+tray-3,y+3)],STEEL[4])
    screw(p,left+2,y+1)
    screw(p,left+tray-4,y+1)
    p.box(left+3,y+5,tray-6,2,INK)
    stem=x-3*toward
    p.oval(stem-8,y-9,17,9,BRASS[0])
    p.oval(stem-6,y-9,13,6,BRASS[2])
    p.line([(stem-5,y-6),(stem-2,y-8),(stem+3,y-8)],BRASS[4])
    column(p,stem-4,y-32,9,27,BRASS,True)
    brass_union(p,stem,y-10,13,4)
    brass_union(p,stem,y-30,12,5)
    left_join=positions[0]-4
    column(p,left_join,y-35,positions[-1]-positions[0]+9,8,BRASS)
    p.box(left_join+2,y-33,positions[-1]-positions[0]+5,1,BRASS[4])
    for i,u in enumerate(positions):
        lift=(i-1)*2*toward if side and triple else 0
        v=y-34+lift
        handle=[RED,TEAL,CREAM][i] if triple else TEAL
        # Knob, spindle, body, union nut, spout and the narrow outlet.
        column(p,u-2,v-15,5,16,STEEL)
        p.frame(u-4,v-18,9,9,handle)
        p.box(u-2,v-16,5,1,handle[4])
        p.box(u-1,v-14,3,1,CREAM[4])
        brass_union(p,u,v+1,10,6)
        n=u+6*toward
        if facing!='north':
            p.line([(u,v+6),(n,v+9),(n+2*toward,v+13)],STEEL[0],5)
            p.line([(u-1,v+6),(n-1,v+9),(n+2*toward-1,v+12)],STEEL[3],2)
            p.box(n+2*toward-2,v+12,5,2,STEEL[0])
            p.box(n+2*toward-2,v+12,3,1,STEEL[4])
        else:
            screw(p,u-1,v+8,STEEL)
        p.box(u+1,v+4,2,1,TEAL[1])
    p.box(stem-1,y-21,1,4,BRASS[4])
    p.box(stem+2,y-13,2,2,BRASS[1])
    return {'default':p.im}


def barrel(w,h,facing,kind):
    p=Pixels((w,h),84)
    steel=kind=='keg'
    cloth=kind=='sake_cask'
    ramp=STEEL if steel else SAKE if cloth else WALNUT
    cx=w//2
    cap=6 if steel else 7
    base=h-4
    depth=base-cap
    top_radius=w//3-1 if cloth else w//3
    for v in range(depth):
        t=v/(depth-1)
        r=round(top_radius+3*sin(pi*t))
        for u in range(-r,r+1):
            shade=1.0+2.15*sin(pi*(u+r)/(r*2))-.46*u/r
            if abs(u)==r:
                shade=0
            if steel:
                shade+=.13*sin(u*1.7+v*.44)
                if v in (4,6,depth-7,depth-5):
                    shade+=.6
            elif cloth:
                shade+=(-.62 if v%4==0 else .17 if u%3==1 else 0)
                shade+=p.rng.uniform(-.18,.18)
            else:
                slat=((u+r)*7//max(1,2*r))
                mark=((u+r)*7)%(2*r)
                shade+=(.19 if slat%2 else -.08)+.14*sin(v*.53+u*2.2)
                if mark<=5 and abs(u)<r:
                    shade-=.7
            p.box(cx+u,cap+v,1,1,value(ramp,shade))
        if v in (4,5,9,10,depth-7,depth-6,depth-3):
            metal=SAKE if cloth else STEEL if steel else BRASS
            for u in range(-r,r+1):
                shade=1.1+1.8*sin(pi*(u+r)/(r*2))-.5*u/r
                if v in (4,9,depth-7):
                    shade+=.58
                elif v in (5,10,depth-6):
                    shade-=.48
                p.box(cx+u,cap+v,1,1,value(metal,shade))
    p.oval(cx-top_radius,1,2*top_radius+1,12,ramp[0])
    p.oval(cx-top_radius+1,1,2*top_radius-1,9,ramp[3])
    p.oval(cx-top_radius+3,3,2*top_radius-5,5,ramp[2])
    p.line([(cx-top_radius+3,4),(cx-4,2),(cx+3,2)],ramp[4])
    if steel:
        p.oval(cx-4,2,9,5,STEEL[0])
        p.oval(cx-2,2,5,3,STEEL[4])
        p.box(cx-1,3,3,1,TEAL[1])
        p.tag(cx-4,h//2+1,BLUE)
        gouges(p,7,13,w-13,h-27,STEEL,8)
    elif cloth:
        for offset in (-7,7):
            p.line([(cx+offset,7),(cx+offset-2,h//2),(cx+offset,h-6)],SAKE[1],2)
            p.line([(cx+offset-1,8),(cx+offset-3,h//2)],SAKE[4])
        if facing!='north':
            x=4 if facing=='west' else w-16 if facing=='east' else cx-6
            edging(p,x,h//2-6,12,15,CREAM)
            p.line([(x+3,h//2-1),(x+5,h//2-4),(x+8,h//2-1)],RED[2])
            p.line([(x+3,h//2+2),(x+8,h//2+2),(x+5,h//2+5)],INK)
            p.box(x+3,h//2+6,5,1,RED[2])
        p.line([(cx-5,4),(cx,7),(cx+4,4)],SAKE[0])
        p.line([(cx-4,4),(cx,6),(cx+4,4)],SAKE[4])
    else:
        for v in (cap+5,base-6):
            for u in (-7,6):
                screw(p,cx+u,v,BRASS)
        for x in range(cx-7,cx+9,4):
            p.line([(x,4),(x+1,7)],WALNUT[1])
        gouges(p,6,16,w-11,h-30,WALNUT,6)
        if facing!='north':
            x=8 if facing=='west' else w-9 if facing=='east' else cx
            brass_union(p,x,h-14,7,4)
            p.box(x+1,h-12,4,2,BRASS[3])
            p.box(x+3,h-11,2,3,BRASS[1])
    return {'default':p.im}


def bottle(p,x,y,ramp,style=0):
    """A sake bottle, beer bottle, flask or jar, with distinct shoulders and labels."""
    h=(15,17,12,11)[style]
    w=(7,6,9,8)[style]
    top=y-h
    if style<2:
        p.box(x+2,top,w-4,5,ramp[0])
        p.box(x+1,top,w-2,2,BRASS[3])
        p.box(x+2,top+2,1,4,ramp[3])
        p.poly([(x+2,top+4),(x+w-3,top+4),(x+w-1,top+8),(x+w-1,y-2),
                (x+w-2,y-1),(x+1,y-1),(x,y-2),(x,top+8)],ramp[0])
        p.box(x+1,top+8,w-2,h-10,ramp[2])
        p.box(x+1,top+9,1,h-11,ramp[4])
    elif style==2:
        p.poly([(x+3,top),(x+w-4,top),(x+w-4,top+3),(x+w-1,top+5),
                (x+w-1,y-2),(x+w-2,y-1),(x+1,y-1),(x,y-2),(x,top+5),
                (x+3,top+3)],ramp[0])
        p.box(x+3,top,w-6,2,BRASS[3])
        p.box(x+1,top+5,w-2,h-7,ramp[2])
        p.box(x+2,top+5,1,4,ramp[4])
    else:
        p.frame(x,top+2,w,h-2,ramp)
        p.box(x+1,top,w-2,3,BRASS[2])
        p.box(x+2,top+1,w-4,1,BRASS[4])
    p.box(x+1,y-7,w-2,4,CREAM[3])
    p.box(x+2,y-7,w-3,1,CREAM[4])
    p.box(x+2,y-6,w-4,1,RED[2] if style%2 else BLUE[1])
    p.box(x+2,y-4,2,1,ramp[1])
    p.box(x+2,y-2,w-4,1,ramp[3])


def glass(p,x,y,style):
    w,h=((7,9),(8,7),(7,11))[style]
    top=y-h
    p.poly([(x,top),(x+w-1,top),(x+w-2,y-2),(x+w-3,y-1),(x+2,y-1),(x+1,y-2)],STEEL[1])
    p.box(x+1,top+1,w-2,h-3,'#526361')
    p.box(x+1,top,w-2,1,STEEL[4])
    p.box(x+1,top+2,1,h-4,STEEL[3])
    p.box(x+w-3,top+3,1,h-6,'#99b4b4')
    p.box(x+2,y-2,w-3,1,STEEL[4])


def backbar(w,h,facing,kind):
    p,g,t=Pixels((w,h),11),Pixels((w,h),51),Pixels((w,h),23)
    side=facing in ('west','east')
    reverse=facing=='north'
    exposed=facing=='west'
    p.box(4,h-5,7,5,INK)
    p.box(w-11,h-5,7,5,INK)
    edging(p,1,3,w-2,h-7,WALNUT,'wood')
    worktop(p,0,0,w,6,WALNUT)
    if reverse:
        for x in range(4,w-4,12):
            edging(p,x,12,min(12,w-4-x),h-19,WALNUT,'wood')
            if x+7<w:
                screw(p,x+4,h-12,WALNUT)
        gouges(p,4,h-18,w-8,10,WALNUT)
        return {'default':p.im}
    start,end=(4,w-8) if exposed else (8,w-4) if side else (5,w-5)
    p.box(start,13,end-start,h-20,WALNUT[0])
    p.box(start+2,13,end-start-3,h-21,WALNUT[1])
    for y in range(17,h-9,5):
        p.box(start+1,y,end-start-2,1,WALNUT[0])
        p.box(start+2,y+1,end-start-4,1,WALNUT[2])
    count=3
    step=(h-15)//count
    glass_rack=kind=='glass_rack'
    for row in range(count):
        y=13+(row+1)*step-6
        p.box(start+1,y-3,end-start-2,4,WALNUT[2])
        u=start+2
        i=0
        while u+7<end:
            style=(i+row*2)%4
            if (i+row*5)%6!=4:
                if glass_rack:
                    glass(g,u,y,(i+row)%3)
                else:
                    bottle(g,u,y,(TEAL,BRASS,BLUE,SAKE,LACQUER)[(i+row)%5],style)
            u+=([7,6,9,8][style] if not glass_rack else 7)+2
            i+=1
        edging(t,start,y,end-start,5,WALNUT)
        gouges(t,start,y+1,end-start,5,WALNUT,3)
        if not glass_rack and end-start>31:
            t.tag(start+5+row*3,y+1,RED)
            if row!=1:
                t.tag(end-14,y+1,TEAL)
        else:
            screw(t,start+3,y+2,BRASS)
    if side:
        u=w-8 if exposed else 1
        edging(t,u,10,7,h-16,WALNUT,'wood')
        gouges(t,u+1,17,6,h-25,WALNUT,4)
    edging(t,2,h-9,w-4,6,WALNUT,'wood')
    return {'shell':p.im,'contents':g.im,'trim':t.im}


def counter(w,h,facing,kind):
    p=Pixels((w,h),76)
    side=facing in ('east','west')
    rear=facing=='north'
    y=h-(56 if side else 40)
    y=max(2,y)
    depth=24 if side else 14
    p.box(5,h-6,7,6,INK)
    p.box(w-12,h-6,7,6,INK)
    edging(p,1,y+10,w-2,h-y-14,WALNUT,'wood')
    line=y+depth+7
    if rear:
        p.box(5,line,w-10,h-line-7,WALNUT[0])
        p.box(7,h-11,w-14,2,WALNUT[2])
        p.box(w//2-1,line,3,h-line-8,WALNUT[1])
    else:
        for x in range(5,w-6,24):
            edging(p,x,line,min(22,w-x-5),h-line-8,WALNUT,'wood')
            screw(p,x+3,line+3,BRASS)
        p.box(5,h-10,w-10,2,BRASS[1])
        p.box(8,h-10,w-16,1,BRASS[3])
    worktop(p,0,y,w,depth,WALNUT)
    gouges(p,7,y+2,w-14,depth-1,WALNUT,8)
    p.line([(10,y+9),(13,y+6),(18,y+4),(24,y+4),(27,y+6)],WALNUT[1])
    p.line([(11,y+9),(14,y+7),(18,y+6),(22,y+6)],WALNUT[3])
    if kind=='service':
        x=6 if facing!='east' else 9
        edging(p,x,y+3,w-x-6,depth-2,STEEL)
        p.box(x+3,y+6,w-x-12,depth-8,STEEL[0])
        for u in range(x+4,w-7,4):
            p.box(u,y+6,1,depth-6,STEEL[3])
        screw(p,x+2,y+5)
    if kind=='corner':
        x=w-9 if facing in ('south','east') else 0
        v=y if facing in ('south','west') else y+depth-1
        p.box(x,v,9,9,(0,0,0,0))
        p.box(w-10 if x else 9,v+1,1,7,WALNUT[3])
    return {'default':p.im}
