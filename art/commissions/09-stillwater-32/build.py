"""Build the Stillwater atlas, individual tiles, and a native-size example."""
from pathlib import Path
import sys
import json
from random import Random
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parent
sys.path.insert(1,str(ROOT.parents[2]/'art/source'))
from ground import MATERIALS, surface, edges, transition, ripple, margins
from details import detail, BAMBOO


def save(image,path):
    target=ROOT/path
    target.parent.mkdir(exist_ok=True,parents=True)
    image.save(target)
    return path


def build():
    masks=edges()
    simple=Image.new('RGBA',(512,len(MATERIALS)*32))
    manifest=dict(tile_px=32,corner_bits=dict(NW=1,NE=2,SW=4,SE=8),materials=[],overlays={})
    tiles={}
    for row,name in enumerate(MATERIALS):
        base=surface(name,32)
        large=surface(name,128)
        small_noise=margins(32,100+row)
        large_noise=margins(128,100+row)
        atlas=Image.new('RGBA',(512,512))
        for m,d in enumerate(masks):
            small=transition(base,d,name,small_noise)
            simple.paste(small,(32*m,32*row))
            if m==15:
                save(small,f'tiles/{name}.png')
            for phase in range(16):
                x,y=phase%4*32,phase//4*32
                tile=transition(large.crop((x,y,x+32,y+32)),d,name,large_noise[y:y+32,x:x+32])
                tiles[name,phase,m]=tile
                atlas.paste(tile,(32*m,32*phase))
        manifest['materials'].append(dict(name=name,row=row,tile=f'tiles/{name}.png',
            repeat=save(large,f'repeats/{name}.png'),atlas=save(atlas,f'corners/{name}.png')))
    save(simple,'quick-paint.png')
    props={}
    for name in ['step_1','step_2','step_3','step_4','step_5','step_6',*BAMBOO,'moss_island','standing_stone','rings_3','rings_5']:
        if name.startswith('rings'):
            n=int(name[-1])*32
            image,anchor=ripple(n),(n//2,n//2)
        else:
            image,anchor=detail(name)
        props[name]=(image,anchor)
        manifest['overlays'][name]=dict(file=save(image,f'overlays/{name}.png'),anchor_px=anchor,size_px=image.size)
    (ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
    garden(tiles,props)
    sheet=Image.new('RGB',(880,520),'#243941')
    draw=ImageDraw.Draw(sheet)
    for i,name in enumerate(BAMBOO):
        image,(ax,ay)=props[name]
        x,y=110+i%4*220,215+i//4*260
        sheet.paste(image,(x-ax,y-ay),image)
        draw.text((x,y+26),name[7:].replace('_',' ').title(),anchor='mm',
                  font=ImageFont.load_default(size=16),fill='#ffe2af')
    save(sheet,'bamboo.png')
    sheet=Image.new('RGB',(800,len(MATERIALS)*88+16),'#203438')
    draw=ImageDraw.Draw(sheet)
    for i,name in enumerate(MATERIALS):
        y=i*88+8
        draw.text((15,y+35),name.replace('_',' ').title(),font=ImageFont.load_default(size=17),fill='#ffe2af')
        im=Image.open(ROOT/f'repeats/{name}.png')
        for x in range(172,556,128):
            sheet.paste(im.crop((0,0,128,76)),(x,y))
        for j,m in enumerate([1,3,7,5,9,11,10,12,14,6]):
            tile=tiles[name,j,m]
            sheet.paste(tile,(575+j%5*41,y+j//5*38),tile)
    save(sheet,'materials.png')


def garden(tiles,props):
    out=Image.new('RGBA',(832,480))
    def layer(name,inside):
        for j in range(15):
            for i in range(26):
                mask=sum(bit for dx,dy,bit in [(0,0,1),(1,0,2),(0,1,4),(1,1,8)] if inside(i+dx,j+dy))
                out.alpha_composite(tiles[name,i%4+4*(j%4),mask],(32*i,32*j))

    def place(name,x,y):
        image,(u,v)=props[name]
        out.alpha_composite(image,(x-u,y-v))

    layer('garden_moss',lambda x,y:True)
    layer('bamboo_trail',lambda x,y:abs(x-[5,5,5,6,6,6,5,5,4,4,4,5,5,6,6,6][y])<=1)
    layer('shrine_flags',lambda x,y:9<=x<=24 and 4<=y<=13)
    layer('moss_flags',lambda x,y:4<=x<=10 and y in (9,10))
    layer('rake_east',lambda x,y:10<=x<=23 and 5<=y<=12)
    for x,y,size in [(431,246,5),(662,304,5),(578,204,3)]:
        place(f'rings_{size}',x,y)
        place('standing_stone' if size==3 else 'moss_island',x,y+12)
    rng=Random(712)
    route=[(303,309),(333,312),(357,326),(383,337),(411,342),(437,335),
           (461,324),(484,311),(510,301),(532,285),(557,275),(583,264),
           (607,250),(632,238),(659,228),(687,224),(712,232),(737,245)]
    for i,(x,y) in enumerate(route):
        place(f'step_{1+i%6}',x,y)
    for i,x in enumerate(range(-5,880,52)):
        place(list(BAMBOO)[(i*3)%8],x,rng.randint(92,130))
    for i,(x,y) in enumerate([(45,180),(24,282),(251,232),(15,400),(61,473),(799,267),(821,419),(263,482)]):
        place(list(BAMBOO)[i],x,y)
    for i,x in enumerate(range(310,805,61)):
        name=list(BAMBOO)[i%8]
        place(name,x,425+props[name][1][1]+rng.randint(-12,22))
    save(out.convert('RGB'),'stillwater.png')


if __name__=='__main__':
    build()

