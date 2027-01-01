"""Run with Python and Pillow from any working directory."""
import json
import sys
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parent
PROJECT=ROOT.parents[2]
sys.path.insert(1,str(PROJECT/'art/source'))
from locale_pixels import Pixels
from joinery import finish
from garden import TREES, BEDS, tree, bed
from fronts import FRONTS


def build():
    sprites={}
    records=[]
    for group,items in [('facades',FRONTS),('trees',TREES),('beds',BEDS)]:
        (ROOT/group).mkdir(exist_ok=True)
        for name in items:
            p=Pixels((400,320),(200,280),name)
            if group=='facades':
                draw,w,h=items[name]
                draw(p)
                image=finish(p)
            else:
                w=h=1
                (tree if group=='trees' else bed)(p,name)
                image=p.image
            left,top,right,bottom=image.getbbox()
            assert left>0 and top>0 and right<400 and bottom<320
            sprite=image.crop((left-1,top-1,right+1,bottom+1))
            anchor=(201-left,281-top)
            path=f'{group}/{name}.png'
            sprite.save(ROOT/path)
            sprites[name]=(sprite,anchor)
            records.append(dict(id=name,file=path,canvas_px=sprite.size,ground_anchor_px=anchor,
                                suggested_footprint_tiles=[w,h],view='south' if group=='facades' else 'fixed'))
    (ROOT/'manifest.json').write_text(json.dumps(dict(tile_px=32,scale=1,assets=records),indent=2)+'\n')
    return sprites


def paste(canvas,sprites,name,x,y):
    sprite,(ax,ay)=sprites[name]
    canvas.alpha_composite(sprite,(x-ax,y-ay))


def review(sprites):
    sheet=Image.new('RGBA',(1360,936),'#23383d')
    d=ImageDraw.Draw(sheet)
    font=ImageFont.load_default(size=15)
    for items,cols,top,height in [(FRONTS,4,0,280),(TREES,5,280,228),(BEDS,4,508,140)]:
        width=sheet.width//cols
        for i,name in enumerate(items):
            x=i%cols*width+width//2
            y=top+(i//cols+1)*height
            paste(sheet,sprites,name,x,y-40)
            d.text((x,y-17),name.replace('_',' ').title(),font=font,anchor='mm',fill='#ffe4b1')
    sheet.save(ROOT/'collection.png')


def lane(sprites):
    src=Image.open(PROJECT/'src/Game/assets/original/seaside/terrain.png')
    grass=Image.new('RGBA',(128,128))
    for i in range(64):
        x,y=i%16*16,144+i//16*16
        grass.paste(src.crop((x,y,x+16,y+16)),(i%8*16,i//8*16))
    out=Image.new('RGBA',(1460,462))
    for y in range(0,out.height,128):
        for x in range(0,out.width,128):
            out.paste(grass,(x,y))
    rng=Random(769)
    d=ImageDraw.Draw(out)
    for x in range(out.width):
        d.line((x,351+rng.randrange(6),x,407+rng.randrange(6)),fill=rng.choice(['#c1a27c','#c5a781','#c3a57e']))
    for _ in range(3900):
        x,y=rng.randrange(out.width),rng.randint(354,409)
        d.line((x,y,x+rng.randrange(4),y),fill=rng.choice(['#a4876e','#dbbd90','#ffdfa5','#bb966d']))
    for x in range(0,1540,105):
        paste(out,sprites,rng.choice(list(TREES)),x,rng.randint(131,208))
    for x,name in zip([188,544,905,1262],FRONTS):
        for y in range(322,354,8):
            d.rounded_rectangle((x-27,y,x+27,y+7),3,'#aa9986','#655963')
            d.line((x-23,y+1,x+23,y+1),fill='#e1cbae')
        paste(out,sprites,name,x,326)
    for x,name in zip([20,366,728,1086,1445],['rain_willow','coral_plum','silk_wisteria','island_mikan','golden_ginkgo']):
        paste(out,sprites,name,x,339)
        for dx in (-39,0,38):
            paste(out,sprites,rng.choice(list(BEDS)[:3]),x+dx,350)
    for i in range(36):
        paste(out,sprites,list(BEDS)[i//3],i*42,rng.randint(441,459))
    out.convert('RGB').save(ROOT/'bloom-lane.png')


if __name__=='__main__':
    sprites=build()
    review(sprites)
    lane(sprites)

