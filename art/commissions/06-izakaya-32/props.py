"""Food, ceramics, textiles and equipment at native resolution."""
from materials import (Pixels, FixtureCanvas, edging, worktop, mix, value, screw,
                       CEDAR, TEAL, STEEL, CREAM, LEAF, RED, GOLD, BLUE, INK)
from fixtures import WALNUT, BRASS, SAKE, LACQUER, gouges, bottle, glass


def plate(p,x,y,w,h,ramp):
    p.oval(x,y+1,w,h,ramp[0])
    p.oval(x+1,y,w-2,h-1,ramp[3])
    p.oval(x+3,y+2,w-6,h-4,ramp[1])
    p.oval(x+4,y+2,w-8,h-5,ramp[2])
    p.line([(x+2,y+3),(x+5,y+1),(x+w//2,y)],ramp[4])
    p.line([(x+w//2,y+h-2),(x+w-6,y+h-3)],ramp[0])


def ceramic(p,x,y,ramp,fill):
    p.poly([(x,y),(x+11,y),(x+10,y+8),(x+8,y+10),(x+3,y+10),(x+1,y+8)],ramp[0])
    p.oval(x+1,y+1,9,8,ramp[2])
    p.box(x+1,y+2,2,4,ramp[4])
    p.oval(x,y-1,12,5,ramp[4])
    p.oval(x+2,y,8,3,fill)
    p.box(x+3,y,4,1,mix(fill,CREAM[4],.42))


def beer_mug(p,x,y):
    p.oval(x+14,y+4,10,15,STEEL[0])
    p.oval(x+16,y+5,7,12,STEEL[3])
    p.oval(x+16,y+7,5,7,(0,0,0,0))
    p.poly([(x,y+3),(x+17,y+3),(x+16,y+22),(x+13,y+25),
            (x+4,y+25),(x+1,y+22)],BRASS[0])
    for u in range(2,16):
        p.box(x+u,y+5,1,17,value(GOLD,2.3+.7*((u+4)%8)/7))
    p.box(x+3,y+9,1,11,CREAM[4])
    p.box(x+5,y+10,1,10,GOLD[4])
    p.box(x+13,y+12,1,10,BRASS[1])
    p.oval(x,y+1,18,7,CREAM[3])
    p.oval(x+1,y,16,7,CREAM[4])
    for u,v in ((3,1),(6,0),(8,3),(13,2),(11,4)):
        p.box(x+u,y+v,2,1,SAKE[3])
    p.box(x+4,y+23,9,2,STEEL[3])
    p.box(x+4,y+23,8,1,CREAM[4])


def skewer(p,x,y,length):
    p.line([(x,y+length),(x+7,y)],GOLD[4])
    for d in range(2,length-2,3):
        u=x+7-(d*7)//length
        v=y+d
        p.poly([(u-2,v),(u,v-1),(u+3,v),(u+3,v+2),(u,v+3),(u-2,v+2)],WALNUT[0])
        p.box(u-1,v,4,2,CEDAR[2])
        p.box(u-1,v,2,1,RED[3])
        p.box(u+1,v+2,2,1,WALNUT[1])


def dish(w,h,kind):
    p=Pixels((w,h),15)
    if kind=='beer':
        beer_mug(p,w//2-11,4)
    elif kind=='bottles':
        for x,y,style,palette in [(9,h-2,0,TEAL),(24,h-4,1,BRASS),(38,h-2,2,BLUE)]:
            bottle(p,x,y,palette,style)
    elif kind=='sake_set':
        p.poly([(15,6),(22,6),(23,12),(27,18),(26,24),(22,27),(14,27),(10,23),
                (10,18),(14,12)],BLUE[0])
        p.oval(11,12,15,14,CREAM[3])
        p.box(15,7,8,10,CREAM[3])
        p.oval(14,5,10,5,CREAM[4])
        p.oval(16,6,6,2,BLUE[1])
        p.line([(12,18),(13,21),(17,23),(23,22)],TEAL[2],2)
        p.box(15,11,1,8,CREAM[4])
        ceramic(p,31,18,CREAM,SAKE[2])
        ceramic(p,44,16,BLUE,CREAM[3])
    elif kind=='condiments':
        worktop(p,9,17,w-18,7,WALNUT)
        bottle(p,11,22,RED,0)
        bottle(p,24,23,TEAL,3)
        edging(p,39,12,12,13,CEDAR,'wood')
        for i in range(5):
            p.line([(41+i*2,17),(42+i*2,7+i%2)],SAKE[4 if i%2 else 2])
    elif kind in ('yakitori','edamame','otsumami'):
        plate(p,6,h-20,w-12,16,TEAL)
        if kind=='yakitori':
            for i in range(6):
                skewer(p,12+i*6,h-22+i%3,13)
        elif kind=='edamame':
            for i in range(11):
                x=12+(i%5)*7+i%3
                y=h-18+(i//5)*3+i%2
                p.poly([(x,y+1),(x+3,y),(x+8,y+1),(x+7,y+3),(x+1,y+4)],LEAF[0])
                p.line([(x+1,y+2),(x+4,y+1),(x+6,y+2)],LEAF[3],2)
                p.box(x+3,y+1,2,1,LEAF[4])
        else:
            for i,ramp in enumerate((GOLD,LACQUER,SAKE,TEAL)):
                x=13+i*9
                y=h-17+i%2*3
                p.oval(x,y,7,6,ramp[1])
                p.oval(x+1,y,5,4,ramp[2])
                p.box(x+2,y+1,3,1,ramp[4])
            p.line([(15,h-10),(18,h-13),(21,h-11)],LEAF[3])
    else:
        worktop(p,5,12,w-10,12,LACQUER)
        p.line([(9,16),(w-10,16)],BRASS[2])
        ceramic(p,14,13,CREAM,BRASS[3])
        ceramic(p,36,14,BLUE,TEAL[1])
        p.line([(26,23),(43,21),(49,21)],CEDAR[4])
    return {'default':p.im}


def lantern(w,h):
    p=Pixels((w,h))
    x=w//2
    p.line([(x,2),(x-3,8),(x,12)],STEEL[1])
    p.box(x-5,10,11,5,INK)
    p.box(x-4,10,8,1,BRASS[3])
    for v in range(24):
        bow=round(6*(1-((v-11.5)/12)**2))
        for u in range(-(6+bow),7+bow):
            t=(u+6+bow)/(12+2*bow)
            tone=2.2+1.48*(1-(t-.36)**2*4)-(.50 if v%4==3 else 0)
            if u in (-(6+bow),6+bow):
                tone=.7
            p.box(x+u,14+v,1,1,value(RED,tone))
    p.line([(x-3,21),(x+4,21),(x+1,23),(x+4,25)],LACQUER[0])
    p.line([(x,19),(x,30),(x-3,32)],LACQUER[1],2)
    p.box(x-5,37,11,4,INK)
    p.box(x-4,38,8,1,BRASS[2])
    p.box(x-1,41,3,5,RED[1])
    p.box(x,41,1,4,RED[3])
    return {'default':p.im}


def noren(w,h):
    p=Pixels((w,h))
    edging(p,0,2,w,6,WALNUT,'wood')
    for x in range(2,w-3,20):
        panel=min(18,w-2-x)
        p.poly([(x,7),(x+panel-1,7),(x+panel-1,h-5),(x+6,h-4),
                (x+2,h-6),(x,h-5)],BLUE[1])
        for u in range(1,panel-1):
            p.line([(x+u,8),(x+u,h-7)],value(BLUE,1.35+(u%6)*.18))
        p.oval(x+4,17,panel-8,10,CREAM[3])
        p.line([(x+4,21),(x+8,19),(x+12,21)],BLUE[2])
        p.line([(x+4,23),(x+8,21),(x+12,23)],BLUE[2])
        p.box(x+2,h-8,panel-4,1,BLUE[3])
    return {'default':p.im}


def kitchen(w,h,facing,kind):
    p,g,t=Pixels((w,h),32),Pixels((w,h),15),Pixels((w,h),81)
    side=facing in ('east','west')
    y=max(5,h-(36 if side else 28))
    depth=19 if side else 14
    shell=WALNUT if kind=='prep' else STEEL
    edging(p,1,y+10,w-2,h-y-13,shell,'wood' if kind=='prep' else 'enamel')
    worktop(p,0,y,w,depth,shell)
    p.box(4,h-3,w-8,2,INK)
    p.box(4,h-7,w-8,1,shell[3])
    if kind=='grill':
        edging(p,4,y+3,w-8,depth-2,STEEL)
        p.box(6,y+6,w-12,depth-7,WALNUT[0])
        for x in range(7,w-6,4):
            p.line([(x,y+6),(x-1,y+depth-2)],STEEL[2])
            p.box(x,y+6,1,1,STEEL[4])
            p.box(x,y+depth-4,2,1,LACQUER[2])
        for x in range(9,w-8,9):
            skewer(g,x,y+3,11)
        for x in range(8,w-4,12):
            p.oval(x,y+depth+7,6,5,STEEL[0])
            p.box(x+1,y+depth+8,3,2,STEEL[3])
        edging(t,3,y+depth-1,w-6,4,STEEL)
    elif kind in ('ice_bin','rinse_sink'):
        left=4 if y%2 or facing=='west' else 5
        edging(p,left,y+2,w-left-3,depth-1,STEEL)
        p.box(left+3,y+5,w-left-9,depth-7,BLUE[1])
        p.line([(left+3,y+5),(left+4,y+depth-3),(w-8,y+depth-3)],STEEL[3])
        if kind=='rinse_sink':
            x=w//2
            p.oval(x-5,y+8,10,7,STEEL[1])
            p.oval(x-3,y+9,6,4,STEEL[0])
            p.line([(x,y+6),(x,y-6),(x+3,y-9),(x+7,y-9),(x+8,y-6)],STEEL[0],4)
            p.line([(x-1,y+4),(x-1,y-6),(x+3,y-10),(x+7,y-10)],STEEL[4],1)
            p.box(x+6,y-5,4,2,STEEL[2])
        else:
            for i in range(10):
                x=p.rng.randrange(left+3,w-7)
                v=p.rng.randrange(y+5,y+depth-3)
                p.box(x,v,3,3,BLUE[3])
                p.box(x,v,2,1,BLUE[4])
    else:
        p.frame(5,y+3,w-10,depth-4,CEDAR)
        gouges(p,7,y+5,w-14,depth-7,CEDAR,7)
        p.box(w-15,y+7,9,2,STEEL[4])
        p.box(w-15,y+8,5,2,WALNUT[0])
    gouges(p,5,y+depth+5,w-10,h-y-depth-8,shell,5)
    return {'shell':p.im,'contents':g.im,'trim':t.im} if kind=='grill' else {'default':p.im}


def legacy_native(draw,w,h,facing,kind):
    """Reuse placement drawings and render at native resolution."""
    a,g=FixtureCanvas((w//2,h//2),33),FixtureCanvas((w//2,h//2),94)
    draw(a,g,w//2,h//2,facing,kind)
    p=a.p
    if kind=='crate':
        # Replace the stock shapes with native glass silhouettes.
        g=FixtureCanvas((w//2,h//2),99)
        for x,ramp in ((8,TEAL),(17,BRASS)):
            bottle(g.p,x,h-17,ramp,1)
        for x in range(7,w-4,5):
            p.box(x,h-7,1,3,LACQUER[1])
        p.tag(11,h-13,CREAM)
    elif kind in ('menu','chalkboard','table_card'):
        # Alternating short text strokes at source resolution, with the longest above prices.
        for x in range(9,w-7,8):
            for y in range(9,h-8,6):
                p.box(x,y,1+(x+y)%3,1,WALNUT[1] if kind=='menu' else CREAM[3])
                if (y+x)%3:
                    p.box(x,y+2,2,1,LACQUER[3] if kind=='menu' else TEAL[3])
        gouges(p,4,h-9,w-8,5,CEDAR,4)
    else:
        # Worn timber on seating rungs and tables. Stitches are single native pixels.
        if kind=='zabuton':
            for x in range(6,w-5,3):
                p.box(x,h-20,1,1,BLUE[3])
                p.box(x,h-10,1,1,CREAM[3])
        elif kind=='booth':
            for x in range(9,w-7,5):
                p.box(x,h-17,2,1,LACQUER[3])
            gouges(p,5,h-12,w-10,5,WALNUT,5)
        elif kind=='low_table':
            y=h-(36 if facing in ('west','east') else 22)
            gouges(p,5,y,w-10,7,CEDAR,6)
        else:
            p.box(6,h-5,2,1,CEDAR[4])
            p.box(w-10,h-5,2,1,CEDAR[3])
            gouges(p,5,h-23,w-10,7,LACQUER,3)
    return {'shell':a.image,'contents':g.image} if g.image.getbbox() else {'default':a.image}
