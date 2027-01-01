"""Checkout, practical equipment, and signs for Engawa's island market."""
from draw import Art, INK
from displays import (JADE, CREAM, CEDAR, COOL, GLASS, RED, YELLOW, LEAF, BLUE,
                      RUST, PINK, bevel, plank, price, pack)


def lines(a,x,y,w,ramp,count):
    for i in range(count):
        a.box(x,y+i*3,w-i%2*3,1,ramp)


def checkout(w,h,facing,kind,finish):
    a=Art((w,h),17)
    side=facing in ('west','east')
    customer=facing=='south'
    finish=JADE if finish!='cream' else CREAM
    top=h-(28 if side else 23)
    depth=14 if side else 8
    bevel(a,1,top+6,w-2,h-top-7,finish)
    a.slab(0,top,w,depth,CEDAR)
    shelf=top+depth+4
    if kind=='conveyor':
        x=(2 if facing=='west' else 5) if side else 3 if customer else w//2-1
        width=w-7 if side else w//2+1
        bevel(a,x,top+1,width,depth+1,COOL)
        a.box(x+2,top+3,width-4,depth-3,COOL[0])
        for u in range(x+3,x+width-2,3):
            a.box(u,top+3,1,depth-3,COOL[1])
        a.box(x+1,top+2,width-2,1,COOL[4])
        a.box(x+width-3,top+depth-1,2,2,RED[3])
    elif kind=='bagging':
        bevel(a,3,top+1,w-6,depth-1,COOL)
        a.line([(5,top+3),(w-6,top+2)],COOL[4])
        a.box(4,top-4,2,7,COOL[3])
        a.box(w-6,top-4,2,7,COOL[2])
        a.box(4,top-4,w-8,1,COOL[1])
        a.poly([(6,top-2),(11,top-2),(12,top+3),(5,top+3)],CREAM[3])
    if customer:
        for x in range(4,w-5,9):
            bevel(a,x,shelf,7,max(4,h-shelf-4),finish)
        a.box(4,h-4,w-8,2,finish[0])
        a.box(9,h-6,8,1,CREAM[3])
    else:
        a.box(3,shelf,w-6,max(2,h-shelf-3),finish[0])
        a.box(4,h-6,w-8,1,finish[3])
        if not side:
            a.box(w//2-1,shelf,2,5,finish[2])
    a.box(3,h-2,w-6,1,INK)
    return {'default':a.image}


def payment(w,h,facing,kind,finish):
    a=Art((w,h),14)
    p=COOL if finish in ('charcoal','steel') else CREAM
    if kind=='bell':
        a.oval(2,h-6,w-4,5,p[0])
        a.oval(3,h-7,w-6,5,YELLOW[1] if finish=='brass' else p[2])
        a.oval(4,h-9,w-8,6,YELLOW[3] if finish=='brass' else p[3])
        a.box(w//2-1,h-10,3,2,CREAM[4])
        a.box(w//2-3,h-7,2,2,CREAM[4])
    elif kind=='money_tray':
        x=2
        bevel(a,x,h-8,w-4,7,JADE if finish!='charcoal' else BLUE)
        a.box(x+2,h-5,w-8,2,p[0])
        for i in range(3):
            a.box(4+i*3,h-5,2,2,p[2+i%2])
    elif kind=='terminal':
        bevel(a,3,2,w-6,h-3,p)
        a.face(5,4,w-10,5,GLASS)
        a.box(6,5,3,1,GLASS[4])
        for y in range(10,h-3,2):
            a.box(5,y,w-10,1,p[1])
            a.box(6,y,1,1,p[4])
        a.box(w-6,h-4,2,1,LEAF[3])
    else:
        bevel(a,0,h-10,w,9,p)
        bevel(a,3,2,w-6,h-8,p)
        if facing!='north':
            a.face(5,4,w-10,4,GLASS)
            a.box(6,5,w-13,1,JADE[4])
        else:
            a.box(5,5,w-10,2,p[1])
        for x in range(3,w-2,2):
            a.box(x,h-7,1,2,p[1])
            a.box(x,h-7,1,1,p[4])
        a.box(4,h-4,w-8,2,p[1])
        a.box(w//2-1,h-4,3,1,p[4])
        a.box(w-4,h-11,2,4,CREAM[4])
    return {'default':a.image}


def wheels(a,x,y,p=COOL):
    a.oval(x,y,5,5,INK)
    a.oval(x+1,y+1,3,3,p[2])
    a.box(x+1,y+1,1,1,p[4])


def carrier(w,h,facing,kind,finish):
    a=Art((w,h),49)
    jade=JADE if finish not in ('red','brick') else RED
    if kind in ('basket','stack'):
        n=3 if kind=='stack' else 1
        for i in range(n):
            y=h-9-(n-1-i)*2
            a.poly([(1,y),(w-2,y),(w-4,y+8),(3,y+8)],jade[0])
            a.box(3,y+2,w-6,4,jade[2])
            for u in range(4,w-4,2):
                a.box(u,y+3,1,3,jade[0])
            a.box(1,y,w-2,2,jade[3])
            a.box(3,y+1,w-6,1,jade[0])
            a.box(3,y+6,w-6,1,jade[1])
        if kind=='basket':
            x=3 if facing in ('north','south') else 5
            a.line([(x,y),(x+1,y-5),(w-x-2,y-5),(w-x-1,y)],jade[4])
    elif kind=='cart':
        wheels(a,1,h-5)
        wheels(a,w-6,h-5)
        a.line([(3,h-4),(5,h-11),(w-6,h-11),(w-4,h-4)],COOL[3])
        a.poly([(1,4),(w-4,4),(w-6,h-10),(4,h-10)],COOL[1])
        a.box(3,5,w-8,h-17,COOL[0])
        for u in range(3,w-4,2):
            a.box(u,5,1,h-16,COOL[3])
            a.box(u,5,1,2,COOL[4])
        a.box(3,h-14,w-7,1,COOL[2])
        a.line([(w-6,h-10),(w-4,2),(w-1,1)],COOL[3])
        a.box(w-4,1,4,2,jade[3])
    elif kind=='return':
        # Foreshortened U rails and an open end facing the player.
        for x,u in ((2,8),(w-4,w-10)):
            a.line([(x,h-2),(x,h-10),(u,7),(u,4)],COOL[0],3)
            a.line([(x,h-3),(x,h-10),(u,7),(u,5)],COOL[3])
            a.box(x-1,h-3,4,2,COOL[1])
        a.line([(8,7),(w-10,7)],COOL[1],2)
        a.box(9,6,w-18,1,COOL[4])
        bevel(a,w//2-6,0,12,7,jade)
        a.line([(w//2-4,4),(w//2+3,4),(w//2+1,2)],CREAM[4])
    else:
        wheels(a,2,h-5)
        wheels(a,w-7,h-5)
        a.line([(3,h-5),(3,3),(5,1),(w-6,1),(w-4,3),(w-4,h-5)],COOL[2],2)
        a.line([(4,4),(4,h-6),(w-5,h-6)],COOL[4])
        a.box(4,1,w-8,3,jade[2])
        a.box(5,h-8,w-10,2,COOL[1])
        a.box(5,h-13,w-10,2,COOL[2])
        a.box(6,h-12,w-12,1,COOL[4])
        a.poly([(4,h-5),(w-5,h-5),(w-3,h-2),(2,h-2)],COOL[3])
    return {'default':a.image}


def carton(a,x,y,w,h,state):
    plank(a,x,y+4,w,h-4,RUST)
    if state=='open':
        a.box(x+2,y+3,w-4,5,CEDAR[0])
        a.poly([(x,y+4),(x-1,y),(x+w//2-1,y),(x+w//2,y+4)],RUST[3])
        a.poly([(x+w//2,y+4),(x+w//2+2,y),(x+w,y),(x+w-1,y+4)],RUST[2])
        a.box(x+1,y+4,w-2,1,RUST[4])
    else:
        a.slab(x,y,w,4,RUST)
        a.box(x+w//2-1,y+1,2,7,CREAM[3])
    a.box(x+2,y+h-5,4,2,CREAM[4])
    a.box(x+3,y+h-4,2,1,RUST[2])
    a.box(x+w-4,y+h-4,2,1,RUST[1])


def backroom(w,h,facing,kind,finish):
    a,g=Art((w,h),46),Art((w,h),14)
    if kind=='box':
        carton(a,1,h-13,w-2,13,finish)
    elif kind=='box_stack':
        carton(a,0,h-12,w-2,12,'closed')
        carton(a,4,h-22,w-7,11,'open' if finish=='mixed' else 'closed')
    elif kind=='pallet':
        p=RUST if finish=='dark' else CEDAR
        for x in (2,w//2-1,w-5):
            plank(a,x,h-7,4,7,p)
        for y in (h-14,h-10,h-6):
            plank(a,1,y,w-2,4,p)
        for x in range(4,w-3,8):
            a.box(x,h-12,1,1,INK)
    elif kind=='crate':
        p=JADE if finish!='red' else RED
        bevel(a,1,h-12,w-2,11,p)
        a.box(3,h-12,w-6,4,p[0])
        a.box(4,h-11,w-8,2,p[1])
        for x in range(4,w-4,2):
            a.box(x,h-7,1,4,p[0])
        a.box(2,h-8,w-4,1,p[4])
        a.box(6,h-9,w-12,1,p[0])
    elif kind in ('fridge','lockers'):
        p=COOL if finish!='green' else JADE
        bevel(a,0,0,w,h,p)
        n=3 if kind=='lockers' and w>=29 else 2
        span=(w-4)//n
        for i in range(n):
            x=2+i*span
            bevel(a,x,5,span,h-8,p)
            if kind=='fridge' and finish=='open' and i==n-1:
                a.box(x,7,span-3,h-14,GLASS[0])
                for y in range(12,h-5,7):
                    a.box(x+1,y,span-4,1,COOL[4])
                    if span>=9:
                        pack(g,x+1,y,BLUE,'carton',4)
                bevel(a,w-4,6,4,h-10,p)
            else:
                a.box(x+span-3,12,1,6,p[4])
                a.box(x+2,h-7,span-4,1,p[1])
                if kind=='lockers':
                    for y in (8,10,12):
                        a.box(x+2,y,span-4,1,p[1])
                    price(a,x+2,16,JADE)
        a.box(3,h-3,w-6,2,p[0])
    elif kind=='ladder':
        if finish=='folded':
            for x in (4,9):
                a.line([(x,3),(x+2,h-2)],COOL[0],3)
                a.line([(x,3),(x+2,h-3)],COOL[3])
            for y in range(7,h-4,5):
                a.box(5+(y//13),y,5,2,COOL[2])
                a.box(5+(y//13),y,4,1,COOL[4])
            bevel(a,3,1,8,4,YELLOW)
        else:
            for x,u in ((2,6),(w-3,9)):
                a.line([(x,h-2),(u,3)],COOL[0],3)
                a.line([(x,h-3),(u,4)],COOL[3])
            for y in range(7,h-4,5):
                offset=(y-4)//5
                a.box(6-offset,y,5+2*offset,2,COOL[3])
                a.box(6-offset,y+1,5+2*offset,1,COOL[1])
            bevel(a,5,1,7,4,YELLOW)
    elif kind=='desk':
        plank(a,1,h-18,w-2,16)
        a.slab(0,h-23,w,10,CEDAR)
        a.box(w//2,h-11,w//2-2,7,CEDAR[0])
        for y in (h-10,h-6):
            a.box(4,y,9,3,CEDAR[2])
            a.box(6,y+1,3,1,COOL[4])
        if finish=='working':
            bevel(a,w-13,h-20,8,5,CREAM)
            a.line([(w-12,h-15),(w-7,h-19)],COOL[1])
            a.box(4,h-20,5,3,JADE[1])
    else:
        p=JADE if finish=='closed' else COOL
        plank(a,0,0,w,h,CEDAR)
        a.box(2,3,w-4,h-5,CEDAR[0])
        if finish=='open':
            a.poly([(2,3),(7,6),(7,h-5),(2,h-1)],p[2])
            a.box(3,6,1,h-10,p[3])
            a.box(6,h//2,1,2,COOL[4])
        else:
            bevel(a,2,2,w-4,h-4,p)
            bevel(a,4,5,w-8,8,GLASS)
            a.line([(5,9),(8,6)],GLASS[4])
            a.box(w-5,h//2,2,2,CREAM[4])
        a.box(0,h-2,w,2,COOL[2])
    return {'empty':a.image,'merchandise':g.image} if g.image.getbbox() else {'default':a.image}


GLYPHS={
    '営':('10101','11111','00100','01110','01010','01110','11111'),
    '業':('10101','11111','01110','11111','00100','11111','01110'),
    '中':('00100','11111','10101','10101','11111','00100','00100'),
    '休':('01010','01010','10111','11010','01011','01110','01010'),
    '鮮':('10101','11111','11111','10010','11111','10100','10100'),
    '魚':('01110','00100','11111','10101','11111','01010','10101'),
    '野':('11101','10111','11101','01011','11101','01001','11010'),
    '菜':('10101','11111','01010','00100','11111','01110','10101'),
    '米':('10101','01110','00100','11111','00100','01110','10101'),
    '島':('01110','01010','01110','01000','01111','10101','11111'),
    'の':('00000','01110','10101','10101','11001','00010','00100'),
    '店':('00100','11111','10100','10111','10100','11111','11001'),
}
def glyph(a,x,y,c,p):
    for v,row in enumerate(GLYPHS[c]):
        for u,on in enumerate(row):
            if on=='1':
                a.box(x+u,y+v,1,1,p)


def decor(w,h,facing,kind,finish):
    a=Art((w,h),22)
    p=RED if finish in ('red','sale','closed') else JADE
    if kind in ('price','hours','promotion','open','aisle','banner','exterior'):
        if kind=='banner':
            a.box(0,1,w,2,CEDAR[1])
            a.poly([(1,3),(w-2,3),(w-2,h-3),(w//2,h-5),(1,h-3)],p[2])
            a.box(2,4,1,h-9,p[3])
            glyph(a,w//2-2,6,'米' if finish=='rice' else '営',CREAM[4])
            lines(a,4,15,w-8,CREAM[4],2)
        elif kind in ('price','hours','promotion'):
            plank(a,0,1,w,h-2,CEDAR)
            bevel(a,2,2,w-4,h-4,CREAM)
            if kind=='price':
                glyph(a,3,3,'米',p[2])
                a.box(10,4,w-13,1,GLASS[0])
                a.box(10,6,w-14,1,GLASS[0])
            else:
                a.box(5,5,w-10,2,p[2])
                lines(a,5,9,w-10,GLASS[0],(h-11)//3)
                a.box(w-6,h-6,2,2,p[3])
        else:
            bevel(a,0,2,w,h-3,p)
            a.line([(3,2),(w//2,0),(w-4,2)],CEDAR[3])
            word=('休業' if finish=='closed' else '営業中') if kind=='open' else (
                ('鮮魚' if finish=='fish' else '野菜') if kind=='aisle' else '島の店')
            x=(w-6*len(word)+1)//2
            for c in word:
                glyph(a,x,5,c,CREAM[4])
                x+=6
            if kind=='exterior':
                a.line([(4,h-4),(w-5,h-4)],YELLOW[3])
                a.box(4,4,3,2,YELLOW[4])
                a.box(w-7,4,3,2,YELLOW[4])
    elif kind=='mat':
        bevel(a,0,1,w,h-2,JADE if finish=='green' else BLUE)
        for y in range(4,h-3,2):
            a.box(3,y,w-6,1,JADE[1] if finish=='green' else BLUE[1])
        a.box(4,3,w-8,1,CREAM[4])
    elif kind in ('clock','mirror'):
        a.oval(1,1,w-2,h-2,CEDAR[1] if finish=='wood' else COOL[0])
        a.oval(2,2,w-4,h-4,CREAM[4] if kind=='clock' else GLASS[3])
        if kind=='clock':
            x,y=w//2,h//2
            for u,v in ((x,3),(x,h-4),(3,y),(w-4,y)):
                a.box(u,v,1,1,CREAM[1])
            a.line([(x,y-4),(x,y),(x+(3 if finish=='wood' else -3),y+1)],GLASS[0])
        else:
            a.oval(3,3,w-6,h-6,GLASS[2])
            a.line([(4,8),(7,5),(12,4)],GLASS[4])
            a.line([(4,10),(8,9),(12,9)],GLASS[1])
    else:
        bevel(a,0,0,w,h,COOL)
        a.box(2,2,w-4,2,CREAM[4] if finish=='lit' else COOL[2])
        a.box(3,4,w-6,1,COOL[3] if finish=='lit' else COOL[1])
    return {'default':a.image}
