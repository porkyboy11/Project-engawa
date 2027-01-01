"""Stillwater koi pond. Run with Python, Pillow and NumPy."""
from pathlib import Path
import sys,json
from random import Random
from math import sin,cos,pi
import numpy as np
from PIL import Image,ImageDraw
root=Path(__file__).resolve().parent
sys.path.insert(1,str(root.parents[2]/'art/source'))
from ground import edges,margins,field,color
from grove import plume,GREEN
from locale_pixels import Pixels

dest=root/'pond'
dest.mkdir(exist_ok=True)
rng=Random(88)
layers={}
def save(name,im):
    im.save(dest/(name+'.png'))
    layers[name]=im

def pad(seed,flower):
    p=Pixels((32,32),(16,16),seed)
    for x,y,r in [(6,-6,6),(-7,5,5),(-2,-1,9)]:
        for dy,c in [(3,'#123e4c'),(1,'#164738'),(0,'#498a49'),(-1,'#83b849')]:
            p.oval(x-r,y-r*2//3+dy,2*r,round(r*1.4),c)
        p.oval(x-r+1,y-r*2//3,2*r-1,round(r*1.3),'#539947')
        for j in range(8):
            a=j*pi/4
            p.line([(x,y),(x+round((r-2)*cos(a)),y+round((r-2)*.62*sin(a)))],p.rng.choice(['#82b94e','#428449']))
        p.poly([(x,y),(x+r-2,y-3),(x+r-1,y)],'#245344')
        p.box(x-r+2,y-3,3,1,'#c5e76c')
    if flower:
        for row in [0,1]:
            for dx in [-7,7,-4,4,0]:
                y=-4+row*3
                u=dx//(row+1)
                v=y-8+abs(dx)//2
                p.poly([(-4,y),(u-2,v+4),(u,v),(u+2,v+4),(0,y+1)],flower[0])
                p.line([(-2,y),(u,v+1)],flower[1],2)
                p.box(u,v,1,2,'#fffceb')
            p.oval(-5,y-2,6,3,'#ffb537')
            p.box(-4,y-2,3,1,'#fff68b')
    return p.image

def fish(body,spots):
    im=Image.new('RGBA',(16,32))
    d=ImageDraw.Draw(im)
    for sign in [-1,1]:
        d.polygon([(8,21),(8+sign*5,29),(8+sign*4,24),(8,18)],'#ffddad')
        d.polygon([(8,10),(8+sign*7,15),(8+sign*6,10)],'#ffc198')
    for j,w in enumerate([1,2,3,3,4,4,4,4,4,4,3,3,3,3,2,2,2,1,1,1,1]):
        d.line((8-w,j+3,8+w,j+3),body)
        d.point((8+w,j+3),'#bc7962')
    for x,y,c in spots:
        d.ellipse((x-2,y-2,x+2,y+2),c)
        d.line((x-2,y-1,x+1,y-1),c)
    for x in [5,11]:
        d.point((x,7),'#291f36')
    d.line((7,4,8,4),'#fffce0')
    d.line((7,12,7,16),'#fff1bd')
    return im

red='#ff5425'
ink='#283141'
save('kohaku',fish('#fff6d9',[(8,7,red),(6,13,red),(9,17,red)]))
save('showa',fish('#ff8133',[(7,8,ink),(10,12,'#fff8de'),(7,16,ink),(8,20,'#ffe4bb')]))
save('ogon',fish('#ffb51c',[(8,6,'#ffdf55'),(7,12,'#ff9222'),(8,17,'#ffe268')]))
save('lily',pad(1,None))
save('lotus',pad(2,('#cf4583','#ffabca')))
save('snow_lily',pad(3,('#99b6dc','#fffbe0')))
y,x=np.indices((128,128))
cloud=field(128,471)
water=color([25,92,104],cloud*8+np.random.default_rng(9).normal(0,2,x.shape))
im=Image.fromarray(water)
draw=ImageDraw.Draw(im)
for _ in range(124):
    u,v=rng.randrange(128),rng.randrange(128)
    draw.line((u,v,u+rng.randint(1,7),v),rng.choice(['#387c82','#519796','#256571','#194e64']))
im.save(dest/'water.png')
water=np.asarray(im).astype(float)
atlas=Image.new('RGBA',(512,512))
noise=margins(128,43)
for m,d in enumerate(edges()):
    z=np.tile(d,(4,4))+noise*.52
    a=np.clip((z+3)/5,0,1)
    shallows=np.clip(1-z/15,0,1)
    rgb=water+shallows[:,:,None]*[38,60,36]
    rgb[z<3]=[36,74,67]
    rgb[z<1]=[80,100,53]
    rgb+=noise[:,:,None]*np.clip(1-z[:,:,None]/10,0,1)*5
    tile=Image.fromarray(np.clip(rgb,0,255).astype('uint8')).convert('RGBA')
    tile.putalpha(Image.fromarray((a*255).astype('uint8')))
    for j in range(16):
        u,v=j%4*32,j//4*32
        atlas.paste(tile.crop((u,v,u+32,v+32)),(m*32,j*32))
atlas.save(dest/'pond-corners.png')
pond=Image.new('RGBA',(384,256))
rows=['0000000000000','0001111000000','0011111111100','0111111111110','0111111111110','0011111111100','0001111111000','0000001100000','0000000000000']
for j in range(8):
    for i in range(12):
        m=sum(int(rows[j+b][i+a])*bit for a,b,bit in [(0,0,1),(1,0,2),(0,1,4),(1,1,8)])
        u,v=m*32,(i%4+j%4*4)*32
        pond.alpha_composite(atlas.crop((u,v,u+32,v+32)),(i*32,j*32))
pond.save(dest/'bare.png')
for i,(u,v,angle) in enumerate([(124,115,-32),(149,100,33),(178,134,113),(235,107,-119),(264,130,15),(207,163,-78),(92,135,78),(292,108,-25)]):
    sprite=layers[['kohaku','ogon','showa'][i%3]].rotate(angle,expand=True)
    shadow=Image.new('RGBA',sprite.size,'#072e46')
    shadow.putalpha(sprite.getchannel('A').point(lambda a:a//2))
    pond.alpha_composite(shadow,(u-sprite.width//2+3,v-sprite.height//2+5))
    pond.alpha_composite(sprite,(u-sprite.width//2,v-sprite.height//2))
pad_positions=[(68,103),(87,87),(108,68),(130,75),(193,76),(216,88),(306,138),(283,152),(260,166),(153,164),(128,151),(198,195),(225,192)]
for i,(u,v) in enumerate(pad_positions):
    pond.alpha_composite(layers[['lily','lotus','lily','snow_lily'][i%4]],(u-16,v-16))
draw=ImageDraw.Draw(pond)
for u,v in [(124,106),(235,112),(210,160),(174,86)]:
    for r in [8,14]:
        draw.arc((u-r,v-r//3,u+r,v+r//3),12,146,'#9cdbcf')
        draw.arc((u-r,v-r//3,u+r,v+r//3),195,290,'#65b5b6')
bank=Image.new('RGBA',pond.size)
for i,(u,v) in enumerate([(47,75),(70,53),(98,28),(130,21),(157,21),(187,30),(213,44),(238,52),(272,50),(302,53),(331,60),(350,85),(363,108),(355,139),(332,161),(310,179),(279,184),(252,201),(227,222),(198,226),(173,207),(147,189),(113,186),(86,182),(60,163),(39,144),(21,123),(25,97)]):
    rock=Image.open(root/f'overlays/step_{i%6+1}.png')
    bank.alpha_composite(rock,(u-16,v-16))
    p=Pixels((36,24),(18,14),i)
    plume(p,0,0,rng.randint(6,13),5,GREEN)
    bank.alpha_composite(p.image,(u-27,v-12))
pond.alpha_composite(bank)
pond.save(dest/'koi-pond.png')
background=Image.new('RGBA',pond.size)
grass=Image.open(root/'repeats/garden_moss.png')
for x in range(0,384,128):
    for y in range(0,256,128):
        background.paste(grass,(x,y))
background.alpha_composite(pond)
background.resize((768,512),Image.Resampling.NEAREST).save(dest/'preview.png')
(dest/'manifest.json').write_text(json.dumps(dict(tile_px=32,pond_tiles=[12,8],assembled='koi-pond.png',empty='bare.png',
    atlas='pond-corners.png',columns='NW 1 NE 2 SW 4 SE 8',row='x % 4 + 4 * (y % 4)',overlays={k:list(v.size) for k,v in layers.items()},anchor='centre',fish_view='north'),indent=2))

