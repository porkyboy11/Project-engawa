"""Opt-in waterfront revisions. Writes review copies only."""
from PIL import Image, ImageDraw, ImageFont

from build import GAME, ROOT, put
from draw import Art, BOX, CREAM, FOOD, GLASS, INK, RED, STEEL, TEAL, WOOD


LABELS = ('Fishing boat','Rowboat','Jetty landing','Fishing net','Fish crate','Empty crate',
          'Float buoys','Shell scatter','Driftwood','Red parasol','Blue parasol','Beach grass')


def redesign(a,i):
    x,y = 96,160
    a.oval(x-13,y-3,29,7,'#223a4a52')
    if i in (0,1):
        w = 55 if i==0 else 35
        d = w//2
        hull = [(x-d,y-14),(x-d+10,y-25),(x+d-8,y-24),(x+d,y-15),
                (x+d-8,y-4),(x-d+8,y-4)]
        a.poly(hull,INK)
        a.poly([(u+(1 if u<x else -1),v+1 if v<y-15 else v-1) for u,v in hull],TEAL[2] if i==0 else WOOD[2])
        a.poly([(x-d+4,y-14),(x-d+11,y-22),(x+d-9,y-21),(x+d-4,y-15),
                (x+d-9,y-10),(x-d+9,y-10)],WOOD[0])
        a.line([(x-d+9,y-8),(x+d-8,y-8)],TEAL[4] if i==0 else WOOD[4])
        for u in range(x-d+8,x+d-7,6):
            a.line([(u,y-12),(u+2,y-19)],WOOD[2])
        if i==0:
            a.face(x-11,y-32,24,14,CREAM)
            a.slab(x-13,y-36,28,5,TEAL)
            a.face(x-8,y-27,17,6,GLASS)
            a.box(x,y-26,1,4,GLASS[0])
            a.line([(x+4,y-36),(x+4,y-45),(x+13,y-43)],STEEL[3])
            a.poly([(x+5,y-45),(x+16,y-42),(x+5,y-40)],RED[2])
            for u in (-18,16):
                a.oval(x+u,y-12,5,6,STEEL[0])
                a.box(x+u+1,y-11,2,1,STEEL[3])
        else:
            for u in (-7,4):
                a.face(x+u,y-22,4,12,WOOD)
            a.line([(x-14,y-9),(x+14,y-25)],WOOD[4])
            a.line([(x+9,y-22),(x+14,y-25)],WOOD[2],3)
    elif i==2:
        a.slab(x-19,y-18,38,14,WOOD)
        for v in range(y-15,y-4,3):
            a.box(x-17,v,34,1,WOOD[1])
        for u in (x-19,x+14):
            a.face(u,y-22,5,20,WOOD,grain=True)
            a.box(u+1,y-18,3,2,CREAM[3])
    elif i==3:
        a.oval(x-10,y-9,21,12,TEAL[0])
        for u in range(-9,10,3):
            a.line([(x+u,y-7),(x+u+2,y)],TEAL[2])
        for v in range(-6,1,2):
            a.line([(x-8,y+v),(x+9,y+v-1)],TEAL[3])
        for u,v in [(-8,-7),(1,-8),(8,-4),(-5,0),(4,1)]:
            a.box(x+u,y+v,2,2,CREAM[3])
    elif i in (4,5):
        bx=x-9
        a.face(bx,y-8,18,10,BOX,grain=True)
        a.slab(bx,y-12,18,5,BOX)
        a.box(bx+3,y-10,12,3,WOOD[0])
        if i==4:
            for u in range(bx+3,bx+14,3):
                a.line([(u,y-9),(u+3,y-13)],GLASS[3],2)
                a.box(u+2,y-13,2,1,GLASS[4])
        a.box(bx+7,y-5,5,2,CREAM[4])
    elif i==6:
        a.line([(x-8,y-1),(x-3,y+1),(x+7,y-2)],WOOD[3])
        for u,v in [(-7,-2),(-1,0),(6,-3)]:
            a.oval(x+u-2,y+v-4,5,5,RED[0])
            a.oval(x+u-2,y+v-4,4,4,RED[2])
            a.box(x+u-1,y+v-4,2,1,RED[4])
    elif i==7:
        a.image.paste((0,0,0,0),(0,0,*a.image.size))
        for u,v in [(-5,0),(2,-3),(6,3)]:
            a.poly([(x+u-2,y+v),(x+u-1,y+v-2),(x+u+2,y+v-2),
                    (x+u+3,y+v),(x+u+1,y+v+2)],BOX[1])
            a.box(x+u-1,y+v-1,3,2,CREAM[4])
    elif i==8:
        a.line([(x-10,y-1),(x-2,y-2),(x+4,y-5),(x+12,y-4)],WOOD[0],5)
        a.line([(x-9,y-2),(x-2,y-3),(x+4,y-6),(x+11,y-5)],BOX[3],2)
        a.line([(x+1,y-4),(x-2,y-9),(x-5,y-10)],WOOD[1],2)
        a.box(x-8,y-1,5,1,BOX[2])
    elif i in (9,10):
        ramp=RED if i==9 else TEAL
        a.face(x-1,y-27,3,28,WOOD)
        top=(x,y-38)
        for u,v,c in [(-18,-8,1),(-11,-9,2),(-4,-10,3),(5,-10,2),(12,-9,1)]:
            end=u+8
            a.poly([top,(x+u,y-27),(x+u+1,y-23),(x+end,y-23),(x+end,y-27)],ramp[c])
            a.line([top,(x+u,y-26)],ramp[min(4,c+1)])
            a.box(x+u+1,y-24,7,2,ramp[0])
        a.box(x-1,y-39,3,1,CREAM[4])
    else:
        a.image.paste((0,0,0,0),(0,0,*a.image.size))
        for _ in range(22):
            u=a.rng.randrange(-8,9)
            h=a.rng.randrange(4,15)
            a.line([(x+u//2,y),(x+u,y-h)],FOOD[1][a.rng.randrange(1,5)])
            if h>11:
                a.box(x+u-1,y-h,2,2,CREAM[3])


def main():
    out=ROOT/'locale-review'
    out.mkdir(exist_ok=True)
    source=Image.open(GAME/'locales/waterfront.png').convert('RGBA')
    atlas=Image.new('RGBA',source.size)
    icons=Image.new('RGBA',(160,96))
    sheet=Image.new('RGBA',(780,445),'#263039')
    d=ImageDraw.Draw(sheet)
    font=ImageFont.load_default()
    d.text((12,9),'Waterfront revision / original above, proposed below / sprites shown at 1× native',font=font,fill='#edddbf')
    for i,name in enumerate(LABELS):
        sx,sy=(i%5)*192,(i//5)*176
        a=Art((192,176),42+i)
        redesign(a,i)
        atlas.alpha_composite(a.image,(sx,sy))
        new=a.image.crop(a.image.getbbox())
        icon=new.copy()
        icon.thumbnail((30,30),Image.Resampling.NEAREST)
        icons.alpha_composite(icon,(i%5*32+(32-icon.width)//2,i//5*32+31-icon.height))
        x,y=(i%6)*130,(i//6)*205+24
        d.rectangle((x+3,y,x+126,y+198),fill='#3b4850')
        old=source.crop((sx,sy,sx+192,sy+176))
        old=old.crop(old.getbbox())
        put(sheet,old,x+65-old.width//2,y+94-old.height,1)
        put(sheet,new,x+65-new.width//2,y+173-new.height,1)
        d.text((x+8,y+180),name,font=font,fill='#edddbf')
    atlas.save(out/'waterfront.png')
    icons.save(out/'waterfront_brushes.png')
    sheet.save(out/'waterfront-comparison.png')


if __name__=='__main__':
    main()
