"""Shishi-odoshi, a six-second garden loop."""
from pathlib import Path
import sys,json
from math import sin,cos,pi
from PIL import Image,ImageDraw
root=Path(__file__).resolve().parent
sys.path.insert(1,str(root.parents[2]/'art/source'))
from locale_pixels import Pixels,STONE
from grove import GREEN,PINE,plume,shade
from details import stone
out=root/'shishi-odoshi'
out.mkdir(exist_ok=True)

def cane(p,x,y,u,v):
    for w,c in [(10,'#222c2b'),(8,'#775528'),(6,'#b59543'),(4,'#dcbc56')]:
        p.line([(x,y),(u,v)],c,w)
    vertical=x==u
    a,b=(-2,0) if vertical else (0,-2)
    p.line([(x+a,y+b),(u+a,v+b)],'#ffeb95')
    for t in [.16,.65]:
        i,j=round(x+(u-x)*t),round(y+(v-y)*t)
        p.line([(i+2*a,j+2*b),(i-2*a,j-2*b)],'#554631',3)
        p.line([(i+2*a,j+2*b),(i-a,j-b)],'#ebd574')

def render(i):
    p=Pixels((128,128),(64,108),74)
    shade(p,51,15)
    stone(p,-33,-13,19,13,True)
    stone(p,39,-10,16,12,True)
    for x in (-45,-33,37):
        plume(p,x,-9,12,8,PINE,.8)
    cane(p,-36,-17,-36,-83)
    cane(p,-36,-76,-13,-73)
    p.oval(-17,-77,7,9,'#ffe590')
    p.oval(-16,-76,5,7,'#443328')
    for y,c in [(-6,0),(-9,1),(-12,2),(-15,3),(-17,4)]:
        p.oval(-14,y-14,63,31,STONE[c])
    p.oval(-10,-29,55,24,'#25323e')
    p.oval(-9,-26,53,21,'#22616a')
    p.oval(-6,-23,47,17,'#368c88')
    p.box(1,-21,17,1,'#8ed6ba')
    for x in [-10,0,23,40]:
        plume(p,x,-4,7,4,GREEN,.5)
    for x in [-32,-15]:
        plume(p,x,-3,10,6,GREEN)
    for x in [-43,-37,-27,-20]:
        p.oval(x,-11,5,4,'#dc638f')
        p.box(x+1,-11,2,2,'#ffeab5')
    cane(p,-4,-10,-4,-50)
    for y in range(-70,-42):
        p.box(-14,y,3,1,'#56bacc')
        p.box(-14,y,1,1,'#d3ffff' if (y-i*3)%7<4 else '#91dede')
    tilt=-.15+.08*min(i/38,1)
    if 38<=i<=44:
        tilt=-.07+.71*(1-cos(pi*(i-38)/6))/2
    if 44<i<=48:
        tilt=.64
    if i>48:
        tilt=.64-.79*(1-cos(pi*min(1,(i-48)/8)))/2
    x,y=round(32*cos(tilt))-4,round(32*sin(tilt))-44
    cane(p,round(-21*cos(tilt))-4,round(-21*sin(tilt))-44,x,y)
    p.oval(x-3,y-5,8,10,'#ffdf83')
    p.oval(x-2,y-4,6,8,'#543720')
    if 41<=i<=51:
        for j in range(5):
            p.line([(x+j-1,y),(x+j+3,y+4),(28+j,-15)],['#287891','#61bacd','#eefeff','#9ce3ed','#429cbb'][j],2)
        for j in range(9):
            p.box(30+round(10*sin(j*4+i)),-16-(i*3+j*5)%8,2,2,'#dbffff')
    for delay in [0,5,10]:
        t=(i-42-delay)%60
        if t<16:
            r=t+2
            p.draw.arc((94-r,93-r//3,94+r,93+r//3),12,320,fill=['#e1ffff','#9be1dc','#69b8af','#439a99'][t//4])
    cane(p,-4,-6,-4,-45)
    for y in [-47,-44,-41]:
        p.box(-10,y,13,3,'#523827')
        p.box(-9,y,11,1,'#dcad70')
    p.oval(-7,-47,7,7,'#392a28')
    p.oval(-6,-46,4,4,'#cb9254')
    return p.image

sheet=Image.new('RGBA',(1280,768))
grass=Image.open(root/'repeats/garden_moss.png').convert('RGBA')
frames=[]
for i in range(60):
    im=render(i)
    sheet.paste(im,(128*(i%10),128*(i//10)))
    frames.append(Image.alpha_composite(grass,im).resize((384,384),Image.Resampling.NEAREST).convert('RGB'))
sheet.save(out/'fountain.png')
frames[0].save(out/'preview.gif',save_all=True,append_images=frames[1:],duration=100,loop=0)
(out/'manifest.json').write_text(json.dumps(dict(frame_px=[128,128],hframes=10,vframes=6,fps=10,loop=True,anchor_px=[64,108],footprint_tiles=[3,2]),indent=2))
print(Image.open(out/'preview.gif').n_frames)

