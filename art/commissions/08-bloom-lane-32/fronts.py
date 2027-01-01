"""South-facing exteriors. Origin at the foot of the central stairs."""
from math import cos, sin, pi
from locale_pixels import WOOD, STONE, GOLD, PLASTER, RED, BLUE, TEAL
from architecture import (SLATE, COPPER, CHESTNUT, LACQUER, column, brackets, railing,
                          steps, veranda, gable, vine)
from joinery import tone, shade_rect
from garden import shrub, cascade, blossom, BLUE as SKY, PINK, LILAC, WHITE, PEACH

CLAY=('#392030','#723032','#ac4731','#df7544','#ffbc76')
STRAW=('#30212c','#5d3830','#955735','#d89b52','#ffda86')
INDIGO=('#201c37','#302b51','#464575','#716ba0','#adb8d7')


def wall(p,x,y,w,h,wood=CHESTNUT):
    p.panel(x,y,w,h,PLASTER)
    for v in range(y+h-20,y+h-2,6):
        p.plank(x,v,w,7,wood)
    for u in (x+3,x+w-4):
        column(p,u,y,y+h,7,wood)
    brackets(p,x,y,w,wood)
    shade_rect(p,x+2,y+5,w-4,13)


def porch(p,w,wood=CHESTNUT):
    p.panel(-w//2,-18,w,15,STONE,17)
    veranda(p,-w//2-3,-22,w+6,wood)
    steps(p,-13,53,4)


def curtain(p,x,y,ramp):
    p.plank(x-28,y-3,57,4,WOOD)
    for i in range(3):
        for j in range(16):
            u=x-25+17*i+j
            h=22+(i==1)*2-round(2*sin(j*.21))
            for v in range(h):
                level=21+6*sin(j*.57)+v*.41-8*(j==15)-9*(v<3)
                p.box(u,y+v,1,1,tone(ramp,level))
            p.box(u,y+h-3,1,1,PLASTER[3])
        blossom(p,x-18+i*17,y+10,WHITE,3)


def entrance(p,y,ramp,wood=CHESTNUT):
    for x in (-24,0):
        p.panel(x,-81,24,60,wood)
        p.window(x+2,-76,20,32,True,True,wood)
        for u in range(x+3,x+22,4):
            p.plank(u,-43,4,21,wood)
    for s in (-1,1):
        column(p,s*29,y,-18,8,wood,True)
        p.lantern(s*38,y+9,RED,13)
    curtain(p,0,y+6,ramp)


def mill(p):
    wall(p,-105,-108,188,89)
    porch(p,204)
    p.window(-94,-79,47,46,True,True,CHESTNUT)
    p.window(43,-83,32,39,False,True,CHESTNUT)
    p.roof(-134,-184,253,86,STRAW,59,2,True)
    p.roof(-117,-105,213,21,STRAW,14,1,True)
    gable(p,0,-83,42,32,STRAW,CHESTNUT)
    entrance(p,-78,TEAL)
    railing(p,-100,-20,56,CHESTNUT)
    vine(p,-110,-80,50,22,WHITE)
    # Twelve paddles, an offset rear rim, and a pegged hub.
    for shift in (8,0):
        for i in range(12):
            a=i*pi/6+.12
            x,y=99+shift,-51
            u,v=x+round(46*cos(a)),y+round(46*sin(a))
            p.line([(x,y),(u,v)],CHESTNUT[0],6)
            p.line([(x,y),(u,v)],WOOD[2],3)
            p.line([(x,y-1),(u,v-1)],WOOD[4])
            if shift:
                p.plank(u-12,v-3,16,7,CHESTNUT)
        for r in (43,34):
            for j,t in enumerate([0,1,3,2,2,1,0]):
                radius=r-j
                p.draw.ellipse((p.x+x-radius,p.y+y-radius,p.x+x+radius,p.y+y+radius),outline=WOOD[t])
        for r,t in [(11,0),(9,3),(7,1),(5,0),(3,4)]:
            p.oval(x-r,y-r,2*r+1,2*r+1,WOOD[t])
    for i in range(12):
        a=i*pi/6+.12
        p.oval(98+round(40*cos(a)),-52+round(40*sin(a)),3,3,GOLD[4])
    shrub(p,-91,-3,22,SKY)
    shrub(p,61,-2,15,WHITE)


def inn(p):
    wall(p,-117,-161,234,90)
    for i in range(5):
        p.window(-106+i*43,-147,39,48,i!=3,True,CHESTNUT)
    veranda(p,-123,-99,246)
    for x in range(-111,112,37):
        railing(p,x,-100,35,CHESTNUT)
    p.roof(-144,-223,289,65,CLAY,35,3)
    gable(p,0,-162,49,25,CLAY,CHESTNUT,True)
    wall(p,-127,-86,254,70)
    porch(p,266)
    for x in (-119,46):
        p.window(x,-74,73,42,True,True,CHESTNUT)
        railing(p,x,-21,72,CHESTNUT)
    p.roof(-149,-105,299,30,CLAY,20,2)
    entrance(p,-73,INDIGO)
    gable(p,0,-76,43,29,CLAY,CHESTNUT,True)
    for x in (-132,57):
        vine(p,x,-73,76,18,LILAC)
        for u in range(x,x+76,7):
            cascade(p,u,-70,p.rng.randint(12,34),LILAC)
        shrub(p,x+35,-4,19,PINK)


def baths(p):
    for y in range(-221,-80,7):
        p.panel(64,y,28,8,RED,9 if y%2 else 13)
    p.panel(60,-226,36,10,STONE)
    wall(p,-112,-115,224,98,LACQUER)
    porch(p,232,LACQUER)
    for x in (-100,49):
        p.window(x,-91,51,55,True,True,LACQUER)
        railing(p,x,-22,49,LACQUER)
    p.roof(-139,-176,279,66,COPPER,38,4)
    p.roof(-130,-119,261,28,COPPER,19,2)
    entrance(p,-80,BLUE,LACQUER)
    for x in (-39,39):
        column(p,x,-94,-18,9,LACQUER,True)
    gable(p,0,-87,68,58,COPPER,LACQUER,True)
    # Enamel hot spring crest.
    for r,c in [(20,CHESTNUT[0]),(18,GOLD[3]),(16,LACQUER[1]),(14,TEAL[0])]:
        p.oval(-r,-113-r,2*r+1,2*r+1,c)
    p.line([(-10,-111),(-7,-106),(0,-104),(7,-106),(10,-111)],GOLD[4],2)
    for x in (-6,0,6):
        p.line([(x,-110),(x+1,-114),(x-1,-118),(x,-122)],GOLD[4],2)
    for x in (-86,86):
        p.lantern(x,-86,RED,17)
        shrub(p,x,-3,20,PEACH)


def florist(p):
    # Conservatory with a pitched glass roof and sunburst transom.
    wall(p,-124,-115,248,97)
    porch(p,252)
    for x in (-122,44):
        p.window(x,-97,78,69,x>0,False,TEAL)
        for u in range(x+5,x+78,14):
            p.panel(u,-96,3,67,COPPER)
        for y in (-75,-52):
            p.plank(x,y,78,4,COPPER)
        for i in range(5):
            u=x+10+i*14
            p.panel(u-5,-43,11,10,RED)
            shrub(p,u,-44,7,[PINK,WHITE,LILAC][i%3])
        p.roof(x-11,-142,100,38,COPPER,18,1)
        vine(p,x,-101,76,27,PINK)
    wall(p,-44,-142,89,121)
    p.window(-36,-136,73,48,True,False,TEAL)
    for i in range(9):
        a=i*pi/8
        p.line([(0,-89),(round(36*cos(a)),-89-round(45*sin(a)))],COPPER[0],3)
        p.line([(0,-89),(round(36*cos(a)),-89-round(45*sin(a)))],TEAL[3])
    gable(p,0,-141,57,42,COPPER,CHESTNUT)
    p.oval(-10,-166,21,21,COPPER[0])
    blossom(p,0,-156,PEACH,6)
    for x in (-26,0):
        p.panel(x,-84,26,63,TEAL)
        p.window(x+3,-80,20,45,True,False,TEAL)
        p.box(x+12,-79,2,42,TEAL[1])
        p.oval(x+10,-34,5,5,GOLD[3])
    for x in (-36,36):
        column(p,x,-87,-19,7,COPPER)
        p.lantern(x,-72,GOLD,12)
    for i in range(9):
        x=-54+i*12
        ramp=PLASTER if i%2 else RED
        for j in range(19):
            p.box(x,-92+j,12,1,tone(ramp,34-j*.65+3*sin(j*.3)))
        p.oval(x,-81,12,13,ramp[1])
        p.oval(x,-82,12,12,ramp[3])
        p.box(x,-77,12,2,ramp[4])
    for x,c in [(-110,SKY),(-77,PINK),(-53,WHITE),(61,LILAC),(99,PEACH)]:
        p.panel(x-13,-17,27,14,CHESTNUT,6)
        p.panel(x-15,-19,31,5,WOOD)
        shrub(p,x,-18,16,c)


FRONTS={'camellia_baths':(baths,7,5),'wisteria_inn':(inn,8,6),
        'sunwheel_florist':(florist,8,4),'millstream_tea':(mill,7,5)}

