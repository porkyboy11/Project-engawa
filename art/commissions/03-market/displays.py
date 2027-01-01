"""Engawa market materials, gondolas and chilled displays. Native 16 px grid."""
from draw import Art, INK

JADE=('#28383e','#3d5758','#578079','#86aa94','#c7d3ac')
CREAM=('#4d3f49','#937a68','#bca38a','#dfcaaa','#f9e9c5')
CEDAR=('#422b37','#805346','#b98057','#dfab74','#f4c98f')
COOL=('#283443','#465a69','#6d8893','#a5bab7','#e3e9d1')
GLASS=('#22333d','#374e59','#547987','#8fb5b4','#e0eed6')
RED=('#57353e','#94494a','#c9654f','#e99061','#ffc898')
YELLOW=('#56433d','#9a693f','#cf9a55','#efc476','#fff1ae')
LEAF=('#263e38','#3d6142','#668952','#93b065','#daed9d')
BLUE=('#373448','#505974','#7889a4','#a4b6c0','#e8e8d2')
FISH=('#303d50','#576483','#7d97b0','#b3c3c5','#e7ebd3')
PINK=('#56384f','#895568','#b47783','#e99e9f','#ffd5c5')
RUST=('#462d40','#865044','#ac7254','#d5996f','#f6d0a1')
STRIPES=(RED,LEAF,BLUE,YELLOW,PINK,JADE)


def bevel(a,x,y,w,h,p):
    """Corner radius lives in the first and last rows of each chamfered part."""
    a.poly([(x+1,y),(x+w-2,y),(x+w-1,y+1),(x+w-1,y+h-2),(x+w-2,y+h-1),
            (x+1,y+h-1),(x,y+h-2),(x,y+1)],p[0])
    a.box(x+1,y+1,w-2,h-2,p[2])
    a.box(x+1,y+1,w-2,1,p[4])
    a.box(x+1,y+2,1,h-4,p[3])
    a.box(x+w-2,y+2,1,h-4,p[1])
    a.box(x+2,y+h-2,w-4,1,p[1])


def plank(a,x,y,w,h,p=CEDAR):
    bevel(a,x,y,w,h,p)
    for i in range(w*h//19):
        u=a.rng.randrange(2,max(3,w-3))
        v=a.rng.randrange(2,max(3,h-2))
        a.box(x+u,y+v,min(4,w-u-2),1,p[a.rng.choice((1,2,3))])
    if w>=9:
        for u in (x+2,x+w-3):
            a.box(u,y+h-3,1,1,p[0])
            a.box(u,y+h-4,1,1,p[4])


def price(a,x,y,p=RED):
    a.box(x,y,4,2,CREAM[4])
    a.box(x+1,y+1,1,1,p[2])


def pack(a,x,bottom,p,kind,w=5):
    if kind=='bottle':
        a.box(x+1,bottom-9,3,3,p[1])
        a.box(x+1,bottom-9,3,1,p[4])
        a.poly([(x+1,bottom-7),(x+3,bottom-7),(x+w-1,bottom-4),
                (x+w-1,bottom-1),(x,bottom-1),(x,bottom-4)],p[2])
        a.box(x,bottom-4,w,2,CREAM[3])
        a.box(x+1,bottom-6,1,5,p[4])
        a.box(x,bottom-1,w,1,p[0])
    elif kind=='bag':
        a.poly([(x+1,bottom-7),(x+w-2,bottom-7),(x+w-1,bottom-5),
                (x+w-1,bottom-1),(x,bottom-1),(x,bottom-5)],p[1])
        a.box(x+1,bottom-6,w-2,4,p[3])
        a.box(x+1,bottom-5,w-3,1,p[4])
        a.box(x+1,bottom-2,w-3,1,p[2])
    elif kind=='can':
        a.box(x,bottom-6,w,6,p[0])
        a.box(x,bottom-6,w,4,p[2])
        a.box(x,bottom-6,w,1,COOL[4])
        a.box(x+1,bottom-4,1,3,p[4])
    else:
        a.face(x,bottom-7,w,7,p)
        a.box(x+1,bottom-5,w-2,1,CREAM[4])
        a.box(x+2,bottom-3,1,1,p[4])


def seafood(a,x,y,p=FISH):
    a.poly([(x,y+2),(x+3,y),(x+8,y),(x+11,y+2),(x+14,y),(x+14,y+4),
            (x+10,y+2),(x+7,y+4),(x+2,y+4)],p[0])
    a.line([(x+1,y+2),(x+4,y+1),(x+8,y+1)],p[4])
    a.line([(x+3,y+3),(x+7,y+3),(x+11,y+2)],p[2])
    a.box(x+2,y+2,1,1,p[0])


def produce(a,x,y,p,kind):
    if kind=='leaf':
        a.oval(x-1,y-1,7,5,p[0])
        for u,v in [(0,0),(2,-2),(3,0),(1,-1)]:
            a.oval(x+u,y+v,4,4,p[2])
            a.box(x+u,y+v,2,1,p[3])
        a.box(x+2,y+1,1,1,p[4])
    elif kind=='root':
        a.poly([(x,y),(x+4,y),(x+6,y+3),(x+5,y+4),(x+2,y+3)],p[1])
        a.line([(x,y+1),(x+2,y+1),(x+4,y+3)],p[3])
        a.box(x-1,y,2,1,LEAF[4])
    else:
        a.oval(x,y,6,5,p[0])
        a.oval(x,y,5,4,p[2])
        a.box(x+1,y,2,1,p[4])
        a.box(x+3,y-1,2,1,LEAF[2])


def bread(a,x,y,kind):
    if kind=='bun':
        a.oval(x,y,7,5,YELLOW[1])
        a.oval(x,y,6,4,YELLOW[3])
        a.box(x+1,y+1,2,1,CREAM[4])
    else:
        a.oval(x,y,12,5,CEDAR[1])
        a.oval(x,y,11,4,CEDAR[3])
        for u in (2,5,8):
            a.line([(x+u,y),(x+u-1,y+2)],CREAM[4])


def fixture(w,h,facing,kind,finish):
    a,g=Art((w,h),37),Art((w,h),46)
    jade=JADE if finish!='ivory' else CREAM
    side=facing in ('east','west')
    reverse=facing=='north'
    mirrored=facing=='east'
    cold=kind in ('drinks','food')
    double=kind=='aisle'
    promotion=kind=='endcap'
    bakery=kind=='bakery'
    wall=kind in ('wall','storage')
    narrow=kind in ('rice','magazine','seasonal','endcap')
    chassis=(CREAM if finish=='ivory' else COOL) if cold or kind=='storage' else jade
    a.box(2,h-4,w-4,3,INK)
    if side:
        # A hardware end panel leaves just the near shelf mouths visible.
        back=1 if mirrored else w-6
        a.poly([(1,9),(4,5),(w-4,3),(w-2,6),(w-2,h-8),(1,h-3)],chassis[0])
        bevel(a,back,6,5,h-10,chassis)
        flank=7 if mirrored else 2
        length=w-9
        a.box(flank,11,length,h-16,chassis[1])
        for i,y in enumerate(range(20,h-5,9)):
            a.box(flank,y,length,2,chassis[4])
            a.box(flank,y+2,length,1,chassis[0])
            if length>=5:
                pack(g,flank,y,STRIPES[i%6],'can' if cold else 'carton',min(5,length))
            price(a,flank+1,y+1)
        a.box(back+1,h-8,2,2,chassis[4])
        if double:
            a.box(7,6,2,h-11,jade[3])
        return {'empty':a.image,'merchandise':g.image}
    low=promotion or kind in ('rice','magazine','seasonal')
    top=3 if not low else 6
    a.face(1,top+3,w-2,h-top-7,chassis)
    if double:
        plank(a,0,top-2,w,6,CEDAR)
        a.box(5,top+1,w-10,2,jade[0])
        for x in range(8,w-7,10):
            a.box(x,top+1,3,1,jade[3])
    elif cold:
        bevel(a,0,top-1,w,7,COOL)
        a.box(5,top+3,w-10,2,chassis[1])
        a.box(6,top+3,w-12,1,COOL[4])
    elif kind=='storage':
        bevel(a,0,top,w,5,chassis)
        for x in range(4,w-4,5):
            a.box(x,top+2,1,1,chassis[0])
    else:
        plank(a,0,top,w,5,CEDAR)
    if reverse and not double:
        bevel(a,3,top+8,w-6,h-top-14,chassis)
        a.box(5,top+11,w-10,1,chassis[3])
        for y in range(h-12,h-6,2):
            a.box(5,y,w-10,1,chassis[0])
        for x in (4,w-6):
            a.box(x,h-6,1,3,COOL[1])
        return {'empty':a.image}
    inside=top+9
    a.box(3,inside,w-6,h-inside-6,GLASS[0] if cold or kind=='storage' else CEDAR[0])
    if kind=='storage':
        for x in (3,w-5):
            a.box(x,inside,2,h-inside-5,chassis[2])
            for y in range(inside+1,h-6,4):
                a.box(x,y,1,1,chassis[0])
    n=2 if low or bakery else 3
    for row in range(n):
        y=inside+(row+1)*(h-inside-5)//n-1
        lip=chassis if cold or kind=='storage' else CEDAR
        a.box(3,y-3,w-6,3,chassis[1])
        a.box(2,y,w-4,3,lip[2])
        a.box(2,y,w-4,1,lip[4])
        a.box(2,y+2,w-4,1,lip[0])
        for x in range(5,w-5,7):
            price(a,x,y+1)
        if bakery:
            for x in range(5,w-9,10):
                bread(g,x,y-5,'bun' if row==0 else 'loaf')
        elif kind=='storage':
            x=4
            while x<w-8:
                width=min(8+(x+row)%4,w-3-x)
                height=6+(x+row)%3
                plank(g,x,y-height,width,height,RUST)
                g.box(x+width//2,y-height+1,2,3,CREAM[3])
                g.box(x+2,y-3,3,1,CREAM[4])
                x+=width+1
        elif kind=='rice':
            for x in range(3,w-5,5):
                g.oval(x,y-8,6,8,CREAM[1])
                g.oval(x,y-8,5,7,CREAM[3])
                g.box(x+1,y-7,3,1,CREAM[4])
                g.box(x+2,y-4,1,2,RED[2])
        elif kind=='magazine':
            for j,x in enumerate(range(4,w-4,5)):
                g.face(x,y-9,5,9,STRIPES[(j+row)%6])
                g.box(x+1,y-7,3,2,CREAM[4])
                g.box(x+1,y-4,2,2,STRIPES[(j+row)%6][2])
        elif kind=='food':
            for j,x in enumerate(range(4,w-7,8)):
                p=STRIPES[(j+row+1)%6]
                g.face(x,y-6,7,6,CREAM)
                g.box(x+1,y-5,4,3,p[3])
                g.box(x+2,y-4,2,1,p[1])
        else:
            for j,x in enumerate(range(4,w-6,6)):
                p=STRIPES[(row+j//2+{'autumn':2,'promotion':3}.get(finish,0))%6]
                pack(g,x,y,p,'bottle' if kind=='drinks' else 'bag' if promotion or kind=='seasonal' else 'can' if j%3==0 else 'carton')
    if cold:
        for x in range(3,w-3,13):
            a.box(x,inside,1,h-inside-5,GLASS[3])
            a.line([(x+2,inside+5),(x+6,inside+1)],GLASS[4])
            a.box(x+4,inside+7,1,5,COOL[4])
            g.box(x,inside,1,h-inside-5,(0,0,0,0))
            g.box(x+4,inside+7,1,5,(0,0,0,0))
        a.box(5,h-5,w-10,2,COOL[1])
        for x in range(7,w-7,2):
            a.box(x,h-5,1,1,COOL[0])
    else:
        for x in (2,w-3):
            a.box(x,inside,1,h-inside-4,chassis[3])
        if narrow or wall:
            a.box(4,h-5,w-8,1,CEDAR[3])
    if kind in ('seasonal','endcap'):
        p={'autumn':RED,'promotion':YELLOW,'everyday':JADE}.get(finish,PINK)
        bevel(a,3,0,w-6,7,p)
        a.box(5,2,w-10,1,CREAM[4])
        a.box(6,4,w-12,1,CREAM[4])
    return {'empty':a.image,'merchandise':g.image}


def display(w,h,facing,kind,finish):
    a,g=Art((w,h),52),Art((w,h),12)
    side=facing in ('east','west')
    chilled=kind in ('seafood','freezer')
    closed=kind=='freezer' and finish=='closed'
    shell=(CREAM if finish=='ivory' else COOL) if chilled else CEDAR
    if kind=='crate':
        plank(a,0,h-10,w,9,RUST)
        a.slab(0,h-14,w,6,RUST)
        a.box(2,h-12,w-4,4,CEDAR[0])
        for x in range(3,w-2,4):
            a.box(x,h-8,1,5,RUST[1])
            a.box(x+1,h-8,1,4,RUST[3])
        price(a,6,h-5,JADE)
        if finish!='empty':
            for x,y in ((2,h-13),(7,h-14),(9,h-11),(4,h-10)):
                produce(g,x,y,RED if finish=='fruit' else LEAF,'fruit' if finish=='fruit' else 'leaf')
            return {'empty':a.image,'merchandise':g.image}
        return {'empty':a.image}
    y=h-(28 if side else 21)
    depth=14 if side else 9
    bevel(a,1,y+6,w-2,h-y-7,shell)
    a.slab(0,y,w,depth,shell)
    if closed:
        bevel(a,2,y+1,w-4,depth,GLASS)
        a.line([(4,y+4),(8,y+2),(w-6,y+2)],GLASS[4])
        a.box(w//2-2,y+depth-1,4,1,COOL[0])
    else:
        groups=2 if w>=28 else 1
        for i in range(groups):
            x=2+i*(w-4)//groups
            span=(w-4)//groups
            a.box(x,y+2,span-1,depth-1,GLASS[0] if chilled else CEDAR[0])
            if kind=='seafood':
                for v in range(y+3,y+depth,2):
                    for u in range(x+1,x+span-2,3):
                        a.box(u+(v+u)%2,v,2,1,GLASS[(u+v)%2+2])
                seafood(g,x,y+3)
            elif kind=='freezer':
                for u in range(x+1,x+span-4,5):
                    g.face(u,y+3,5,4,STRIPES[u%6])
            else:
                for u in range(x+1,x+span-4,5):
                    p=(LEAF,RED)[i] if finish=='vegetables' else (RED,YELLOW)[i]
                    produce(g,u,y+3,p,'leaf' if finish=='vegetables' and i==0 else
                            'root' if finish=='vegetables' else 'fruit')
                    if side:
                        produce(g,u,y+8,p,'leaf' if finish=='vegetables' else 'fruit')
            a.box(x,y+depth+1,span-1,1,shell[4])
            price(a,x+2,y+depth+3)
        if kind=='seafood':
            a.line([(3,y+2),(5,y),(w-6,y),(w-3,y+2)],GLASS[3])
            a.box(3,y+2,1,7,GLASS[3])
            a.box(w-4,y+2,1,7,GLASS[3])
            a.line([(5,y+3),(9,y+1)],GLASS[4])
    a.box(3,h-4,w-6,2,shell[0])
    if chilled:
        for x in range(5,w-4,3):
            a.box(x,h-6,2,1,COOL[1])
        a.box(w-7,h-8,2,1,JADE[4])
    return {'empty':a.image,'merchandise':g.image} if not closed else {'default':a.image}
