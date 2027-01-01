"""New tended and coastal planting, using the established grove rendering."""
from math import sin

import grove
from locale_pixels import Pixels


PLANTS=(
 ('pink_azalea_border','border',grove.PINK,10,(2,1)),
 ('orange_azalea_border','border',grove.RED,12,(2,1)),
 ('lacecap_hydrangea','lacecap',grove.BLUE,14,(1,1)),
 ('plum_lacecap','lacecap',grove.PLUM,15,(1,1)),
 ('camellia_patio_tree','standard',grove.RED,31,(1,1)),
 ('dwarf_lemon_tree','standard',grove.AMBER,30,(1,1)),
 ('beach_morning_glory','creeper',grove.LILAC,7,(2,1)),
 ('coastal_ice_plant','creeper',grove.PINK,6,(2,1)),
 ('white_spirea','border',grove.WHITE,15,(2,1)),
 ('indigo_bellflower','bells',grove.LILAC,22,(1,1)),
 ('coral_lily','bells',grove.RED,26,(1,1)),
 ('golden_sedge_tuft','sedge',grove.AMBER,18,(1,1)),
)


def flower(p,x,y,ramp,pinwheel=False):
    for dx,dy in ((-2,-1),(1,-2),(1,1),(-1,1)):
        p.oval(x+dx-1,y+dy-1,4,4,ramp[2])
        p.oval(x+dx-1,y+dy-1,3,3,ramp[5])
        p.box(x+dx-1,y+dy-1,1,1,ramp[8])
    p.box(x,y,2,1,grove.AMBER[7])
    if pinwheel:
        p.box(x,y+1,1,1,ramp[9])


def draw(form,palette,height):
    p=Pixels((192,176),(96,160),551+height)
    grove.shade(p,20 if form in ('border','creeper') else 11,7)
    if form in ('border','lacecap','creeper','standard'):
        if form=='standard':
            grove.limb(p,[(0,0),(-2,-6),(1,-16),(-3,-24)],5)
            grove.limb(p,[(0,-13),(8,-23),(11,-24)],4)
            tufts=[(-7,-25,9),(8,-23,9),(1,-31,11)]
        elif form=='border':
            tufts=[(-16,-height+4,10),(-6,-height,10),(6,-height+2,11),(17,-height+5,9)]
        elif form=='lacecap':
            tufts=[(-9,-height+3,7),(0,-height,9),(8,-height+4,7)]
        else:
            tufts=[(-17,-2,10),(-5,-5,10),(8,-4,9),(17,-1,8)]
        for x,y,r in tufts:
            grove.plume(p,x,y,r,max(3,r*2//3),grove.GREEN,.15)
            for i in range(3):
                u=x+p.rng.randint(-r+2,r-2)
                v=y+p.rng.randint(-r//2,1)
                if form=='standard' and palette==grove.AMBER:
                    p.oval(u,v,4,6,palette[2])
                    p.oval(u,v,3,4,palette[6])
                    p.box(u,v,1,1,palette[9])
                elif form=='lacecap':
                    p.oval(u-3,v-2,7,5,palette[2])
                    for dx,dy in [(-3,-1),(0,-3),(2,0),(-1,1)]:
                        p.oval(u+dx,v+dy,3,3,palette[7])
                    p.box(u,v,1,1,palette[5])
                else:
                    flower(p,u,v,palette,form=='creeper')
    elif form=='bells':
        for i in range(9):
            x=p.rng.randint(-10,10)
            y=-p.rng.randrange(max(9,height-10),height+1)
            p.line([(x//2,0),(x,y+3),(x+2,y)],grove.GREEN[3])
            p.poly([(x//2,-3),(x-6,-12),(x,-8)],grove.GREEN[5])
            if i<7:
                flower(p,x+2,y,palette)
                p.box(x+3,y+2,1,2,palette[3])
    else:
        for i in range(23):
            x=p.rng.randrange(-12,13)
            y=-p.rng.randrange(8,height)
            p.line([(x//3,1),(x//2,y//2),(x,y)],grove.GREEN[i%5+2])
            p.line([(x,y),(x-2,y-2)],palette[i%4+4])
    return p.image
