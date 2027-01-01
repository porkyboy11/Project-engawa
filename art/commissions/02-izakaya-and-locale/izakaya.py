"""Warm cedar, lacquer and brass fixtures at Engawa's 16 px source scale."""
from math import sin

from draw import Art, BOX, CREAM, GLASS, INK, RED, STEEL, TEAL, WOOD, seating

BRASS = ('#594137','#8e623e','#bd914e','#e5bb70','#ffe4a2')
NAVY = ('#272b44','#3d4668','#576686','#8999aa','#c6d1be')
SAKE = (TEAL, RED, NAVY, BRASS)


def bottle(a,x,y,ramp=TEAL,tall=True):
    h=13 if tall else 9
    a.box(x+2,y-h,3,4,ramp[0])
    a.box(x+2,y-h,3,1,BRASS[3])
    a.poly([(x+2,y-h+3),(x+4,y-h+3),(x+6,y-h+6),(x+6,y-1),
            (x+5,y),(x+1,y),(x,y-1),(x,y-h+6)],ramp[0])
    a.box(x+1,y-h+6,5,h-7,ramp[2])
    a.box(x+1,y-h+5,1,h-6,ramp[3])
    a.box(x+2,y-5,3,3,CREAM[3])
    a.box(x+3,y-5,1,2,ramp[1])


def barrel(a,x,y,w,h,ramp=WOOD,steel=False):
    for v in range(h):
        bow=round(2*sin(v/(h-1)*3.14))
        for u in range(-bow,w+bow):
            t=max(0,min(4,round(3.5-8*((u/w)-.34)**2)))
            color=ramp[t]
            if u%4==0 or u==w+bow-1:
                color=ramp[max(0,t-2)]
            if v in (4,h-4):
                color=(STEEL if steel else BRASS)[max(0,t-1)]
            a.box(x+u,y+v,1,1,color)
    a.oval(x,y-3,w,7,ramp[0])
    a.oval(x+1,y-3,w-2,5,ramp[3])
    a.line([(x+2,y),(x+w-3,y)],ramp[4])


def cup(a,x,y,ramp=CREAM,filled=None):
    a.poly([(x,y),(x+6,y),(x+5,y+5),(x+1,y+5)],ramp[0])
    a.box(x+1,y+1,5,3,ramp[2])
    a.box(x+1,y+1,1,3,ramp[4])
    a.oval(x,y-1,7,3,ramp[4])
    a.box(x+2,y,3,1,filled or ramp[1])


def lantern(a,x,y,small=False):
    height=10 if small else 15
    a.line([(x+5,y-4),(x+5,y)],INK)
    for v in range(height):
        bend=round(3*(abs(v-height//2)/(height/2))**2)
        a.box(x+bend,y+v,11-2*bend,1,RED[1] if v%3==2 else RED[2])
        a.box(x+2+bend,y+v,min(4,8-2*bend),1,RED[3] if v%3==2 else BRASS[3])
    a.box(x+3,y-1,5,2,INK)
    a.box(x+3,y+height-1,5,2,INK)
    a.box(x+5,y+3,1,height-6,RED[0])
    a.box(x+6,y+height//2,2,1,RED[0])


def counter(a,goods,w,h,facing,kind):
    side=facing in ('west','east')
    top=h-(28 if side else 21)
    a.face(0,top+6,w,h-top-7,WOOD,grain=True)
    a.box(2,h-4,w-4,3,INK)
    a.slab(0,top,w,12 if side else 8,WOOD)
    rail=top+(17 if side else 13)
    if facing=='north':
        a.box(2,rail,w-4,4,TEAL[0])
        a.box(3,rail+3,w-6,1,TEAL[3])
    else:
        for x in range(3,w-3,6):
            a.box(x,rail,1,max(1,h-rail-4),WOOD[1])
        a.box(2,h-6,w-4,1,BRASS[2])
    if kind=='corner':
        cut_x=w-5 if facing in ('south','east') else 0
        cut_y=top if facing in ('south','west') else top+7
        a.box(cut_x,cut_y,5,5,(0,0,0,0))
    if kind=='service':
        a.face(3,top+2,w-6,5,STEEL)
        for x in range(6,w-5,3):
            a.box(x,top+3,1,2,STEEL[0])


def tap(a,goods,w,h,facing,kind):
    x=w//2
    y=h-4
    a.face(1,y,w-2,4,STEEL)
    a.box(3,y+1,w-6,1,STEEL[0])
    for u in range(4,w-4,2):
        a.box(u,y+1,1,1,STEEL[4])
    n=3 if kind=='triple_tap' else 1
    side=facing in ('east','west')
    span=5 if side or n==1 else 13
    a.face(x-2,y-13,5,13,BRASS)
    a.face(x-span,y-16,2*span+1,5,BRASS)
    for i in range(n):
        u=x+(i-n//2)*(4 if side else 7)
        y0=y-14+(i if side else 0)
        sign=-1 if facing=='west' else 1
        a.box(u,y0-8,2,8,STEEL[1])
        a.face(u-1,y0-9,4,5,SAKE[i])
        a.box(u-1,y0+2,3,4,STEEL[2])
        if facing!='north':
            a.line([(u,y0+4),(u+sign*2,y0+4),(u+sign*2,y0+6)],STEEL[4])
    a.box(x-3,y-1,7,2,BRASS[3])


def backbar(a,goods,w,h,facing,kind):
    side=facing in ('east','west')
    a.face(1,1,w-2,h-2,WOOD,grain=True)
    a.slab(0,0,w,5,WOOD)
    if facing=='north':
        a.face(3,9,w-6,h-13,WOOD,grain=True)
        return
    start=3 if facing!='east' else 7
    end=w-3 if facing!='west' else w-7
    a.box(start,8,end-start,h-12,INK)
    for row, y in enumerate(range(18,h-3,10)):
        a.box(start,y,end-start,2,WOOD[3])
        a.box(start,y+1,end-start,1,WOOD[1])
        for i,x in enumerate(range(start+1,end-4,8)):
            if kind=='glass_rack':
                cup(goods,x,y-5,GLASS)
            else:
                bottle(goods,x,y-1,SAKE[(i+row)%4],False)
    if side:
        u=1 if facing=='east' else w-5
        a.face(u,7,4,h-9,WOOD)


def vessel(a,goods,w,h,facing,kind):
    if kind=='keg':
        barrel(a,3,h-16,w-6,15,STEEL,True)
        a.box(w//2-2,h-16,4,2,STEEL[4])
    else:
        barrel(a,3,h-22,w-6,20,CREAM if kind=='sake_cask' else WOOD)
        label_x=5 if facing=='west' else w-12 if facing=='east' else w//2-4
        if kind=='sake_cask':
            for y in range(h-19,h-4,3):
                a.box(2,y,w-4,1,BOX[1])
            for x in range(3,w-3,4):
                a.box(x,h-20,1,15,CREAM[4])
            if facing!='north':
                a.face(label_x,h-16,8,9,CREAM)
                a.line([(label_x+2,h-11),(label_x+4,h-14),(label_x+6,h-10)],RED[1])
        elif facing!='north':
            a.box(label_x+2,h-10,4,2,BRASS[4])
            a.box(label_x+4,h-9,2,3,BRASS[2])


def kitchen(a,goods,w,h,facing,kind):
    side=facing in ('west','east')
    y=h-(29 if side else 20)
    a.face(1,y+9,w-2,h-y-10,STEEL if kind!='prep' else WOOD)
    a.slab(0,y,w,13 if side else 8,STEEL if kind!='prep' else WOOD)
    if kind=='grill':
        a.box(3,y+3,w-6,7,STEEL[0])
        for x in range(5,w-4,2):
            a.box(x,y+3,1,6,STEEL[2])
        if facing!='north':
            for x in range(5,w-4,7):
                a.box(x,h-6,3,2,RED[2])
        for x in range(5,w-4,6):
            goods.box(x,y+1,1,10,WOOD[4])
            for v in range(y+2,y+8,2):
                goods.box(x-1,v,4,2,RED[2])
                goods.box(x-1,v,2,1,BRASS[3])
    elif kind=='ice_bin':
        a.face(3,y+2,w-6,7,GLASS)
        for x in range(4,w-5,3):
            a.box(x,y+4,2,2,GLASS[4])
        if facing!='north':
            a.box(5,h-7,w-10,1,CREAM[3])
    elif kind=='rinse_sink':
        a.face(3,y+2,w-6,8,GLASS)
        a.box(w//2-2,y-4,2,8,STEEL[1])
        a.box(w//2-1,y-4,4,1,STEEL[4])
        a.box(w//2+2,y-3,1,3,STEEL[3])
    else:
        a.face(3,y+2,w-6,5,BOX)
        a.box(w-8,y+3,4,1,STEEL[4])


def decor(a,goods,w,h,facing,kind):
    if kind=='lantern':
        lantern(a,w//2-5,h-16)
    elif kind=='noren':
        a.face(0,h-20,w,3,WOOD)
        for x in range(1,w-2,10):
            a.poly([(x,h-17),(x+8,h-17),(x+8,h-3),(x+4,h-4),(x,h-3)],NAVY[2])
            a.box(x+1,h-16,1,12,NAVY[3])
            a.box(x+2,h-6,5,1,CREAM[3])
            a.oval(x+2,h-13,5,5,CREAM[4])
            a.box(x+4,h-12,1,3,NAVY[1])
    elif kind in ('menu','chalkboard','table_card'):
        ramp=CREAM if kind=='menu' else TEAL
        a.face(1,1,w-2,h-2,WOOD)
        a.face(3,3,w-6,h-6,ramp)
        for y in range(5,h-4,4):
            for x in range(4,w-4,5):
                a.box(x,y,2+(x+y)%2,1,ramp[0] if kind=='menu' else CREAM[4])
                if y%3==0:
                    a.box(x,y+1,1,1,RED[2])
    else:
        # Genkan crate with a small stock layer.
        a.face(1,h-10,w-2,9,RED)
        a.box(3,h-11,w-6,4,RED[0])
        a.box(2,h-6,w-4,1,RED[3])
        for x in range(3,w-2,3):
            a.box(x,h-6,1,4,RED[0])
        for x in range(4,w-5,5):
            bottle(goods,x,h-9,TEAL,False)


def dish(a,goods,w,h,facing,kind):
    y=h-4
    if kind=='bottles':
        for i,x in enumerate((1,8,16)):
            bottle(a,x,h-1-i%2,SAKE[i])
    elif kind=='sake_set':
        bottle(a,3,h-2,CREAM,False)
        cup(a,12,h-6,TEAL)
        cup(a,18,h-7,CREAM)
    elif kind=='beer':
        a.oval(8,y-7,6,7,GLASS[3])
        a.box(9,y-6,3,5,GLASS[0])
        a.face(3,y-9,8,12,BRASS)
        a.box(4,y-10,6,3,CREAM[4])
        a.box(5,y-7,1,8,BRASS[4])
    elif kind=='condiments':
        bottle(a,1,h-2,RED,False)
        cup(a,9,h-6,CREAM,BRASS[2])
        a.face(16,h-10,6,9,WOOD)
        a.line([(17,h-8),(17,h-14)],CREAM[4])
        a.line([(20,h-8),(21,h-13)],BRASS[3])
    elif kind in ('yakitori','edamame','otsumami'):
        a.oval(1,y-6,w-2,10,TEAL[0])
        a.oval(2,y-6,w-4,8,TEAL[3])
        a.oval(4,y-5,w-8,6,TEAL[2])
        for i in range(4):
            x=5+4*i
            if kind=='yakitori':
                a.line([(x-1,y+1),(x+3,y-6)],WOOD[4])
                a.box(x,y-4,3,3,RED[2])
                a.box(x,y-4,2,1,BRASS[3])
            else:
                ramp=TEAL if kind=='edamame' else BRASS
                a.oval(x,y-5+i%2,4,3,ramp[0])
                a.box(x,y-5+i%2,3,1,ramp[4])
    else:
        a.face(1,y-5,w-2,8,RED)
        a.box(4,y-3,w-8,1,RED[4])
        cup(a,5,y-7,CREAM,BRASS[3])
        cup(a,13,y-6,GLASS,TEAL[1])


def seat(a,goods,w,h,facing,kind):
    if kind=='stool':
        seating(a,h,facing,False)
        a.face(2,h-14,12,6,RED)
    elif kind=='zabuton':
        a.oval(1,h-11,w-2,10,NAVY[0])
        a.face(2,h-11,w-4,8,NAVY)
        for x in range(4,w-3,3):
            a.box(x,h-6,1,2,CREAM[3])
    elif kind=='booth':
        side=facing in ('west','east')
        a.face(1,2,w-2,h-4,WOOD,grain=True)
        a.face(3,4,w-6,h-15,RED)
        for x in range(6,w-4,6):
            a.box(x,7,1,h-22,RED[1])
        if facing!='north':
            a.slab(1,h-(19 if side else 12),w-2,10 if side else 6,RED)
        a.box(3,h-3,w-6,2,WOOD[0])
    elif kind=='low_table':
        side=facing in ('west','east')
        for x in (2,w-6):
            a.face(x,h-9,4,9,WOOD)
        a.slab(0,h-(23 if side else 15),w,16 if side else 8,WOOD)
    else:
        seating(a,h,facing,True)
        a.face(3,h-11,10,4,RED)


# ID, drawing function, variant, south footprint, source canvas height, directional, mounting.
ASSETS=(
 ('bar_counter',counter,'counter',(2,1),25,True,'floor'),
 ('bar_return',counter,'corner',(1,1),24,True,'floor'),
 ('service_counter',counter,'service',(2,1),25,True,'floor'),
 ('single_beer_tap',tap,'single_tap',(1,1),30,True,'counter'),
 ('triple_beer_tap',tap,'triple_tap',(2,1),30,True,'counter'),
 ('bottle_backbar',backbar,'bottle_rack',(2,1),36,True,'floor'),
 ('glass_backbar',backbar,'glass_rack',(2,1),34,True,'floor'),
 ('beer_keg',vessel,'keg',(1,1),19,False,'floor'),
 ('wooden_barrel',vessel,'barrel',(1,1),24,True,'floor'),
 ('wrapped_sake_cask',vessel,'sake_cask',(1,1),24,True,'floor'),
 ('bar_stool',seat,'stool',(1,1),18,True,'floor'),
 ('izakaya_chair',seat,'chair',(1,1),25,True,'floor'),
 ('indigo_zabuton',seat,'zabuton',(1,1),16,False,'floor'),
 ('lacquer_booth',seat,'booth',(2,1),29,True,'floor'),
 ('tatami_low_table',seat,'low_table',(2,1),22,True,'floor'),
 ('yakitori_grill',kitchen,'grill',(2,1),24,True,'floor'),
 ('prep_counter',kitchen,'prep',(2,1),24,True,'floor'),
 ('ice_bin',kitchen,'ice_bin',(1,1),23,True,'floor'),
 ('rinse_sink',kitchen,'rinse_sink',(1,1),25,True,'floor'),
 ('red_chochin',decor,'lantern',(1,1),24,False,'hanging'),
 ('indigo_noren',decor,'noren',(2,1),21,False,'hanging'),
 ('wooden_menu_slats',decor,'menu',(2,1),19,False,'wall'),
 ('chalkboard_menu',decor,'chalkboard',(1,1),24,False,'wall'),
 ('table_menu',decor,'table_card',(1,1),12,False,'counter'),
 ('bottle_crate',decor,'crate',(1,1),20,False,'floor'),
 ('bottle_trio',dish,'bottles',(2,1),16,False,'counter'),
 ('tokkuri_and_cups',dish,'sake_set',(2,1),16,False,'counter'),
 ('draft_beer_mug',dish,'beer',(1,1),16,False,'counter'),
 ('condiment_caddy',dish,'condiments',(2,1),16,False,'counter'),
 ('yakitori_plate',dish,'yakitori',(2,1),14,False,'counter'),
 ('edamame_plate',dish,'edamame',(2,1),14,False,'counter'),
 ('otsumami_plate',dish,'otsumami',(2,1),14,False,'counter'),
 ('lacquer_service_tray',dish,'tray',(2,1),15,False,'counter'),
)
